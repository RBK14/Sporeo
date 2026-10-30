using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.BuildingBlocks.Domain.Time;
using Sporeo.Fixtures.Application.Common.ReadModels;
using Sporeo.Fixtures.Application.Fixtures.Queries.Common;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetAdminFixtureDetails;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetAdminFixtures;
using Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagueDetails;
using Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagues;
using Sporeo.Fixtures.Application.Sports.Queries.GetAdminSportDetails;
using Sporeo.Fixtures.Application.Sports.Queries.GetAdminSports;
using Sporeo.Fixtures.Application.Venues.Queries.GetAdminVenueDetails;
using Sporeo.Fixtures.Application.Venues.Queries.GetAdminVenues;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.Enums;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

[Collection(FixturesPostgresCollection.Name)]
public sealed class AdminQueriesPostgresTests
{
    private const string DatabaseName = "SporeoFixturesAdminQueryTests";
    private static readonly DateTimeOffset Now = new(2026, 9, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task GetAdminFixtures_ShouldFilterAndOptionallyIncludeDeleted()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_Fixtures");
        var seed = await SeedAsync(provider);
        var sender = provider.GetRequiredService<ISender>();

        var active = await sender.Send(new GetAdminFixturesQuery(new PaginationParams(1, 10), new AdminFixtureFilters()));
        active.IsSuccess.Should().BeTrue();
        active.Value.TotalCount.Should().Be(3);
        active.Value.Items.Select(item => item.Id).Should().Equal(
            seed.FixtureCancelled.Id,
            seed.FixtureManual.Id,
            seed.FixtureProvider.Id);

        var providerItem = active.Value.Items.Single(item => item.Id == seed.FixtureProvider.Id);
        providerItem.ExternalProvider.Should().Be(new ExternalProviderReadModel("thesportsdb", "TheSportsDB", "fx-1"));
        providerItem.SyncState.Should().Be(SyncState.Synced);
        providerItem.LeagueName.Should().Be("Premier League");
        providerItem.SeasonName.Should().Be("2026/27");
        providerItem.VenueName.Should().Be("National Stadium");
        providerItem.Audit.CreatedOn.Should().Be(Now);
        providerItem.Audit.IsDeleted.Should().BeFalse();

        var manualItem = active.Value.Items.Single(item => item.Id == seed.FixtureManual.Id);
        manualItem.ExternalProvider.Should().BeNull();
        manualItem.SyncState.Should().Be(SyncState.LocalOnly);

        var withDeleted = await sender.Send(new GetAdminFixturesQuery(
            new PaginationParams(1, 10),
            new AdminFixtureFilters(IncludeDeleted: true)));
        withDeleted.Value.TotalCount.Should().Be(4);
        withDeleted.Value.Items.Should().Contain(item => item.Id == seed.FixtureDeleted.Id && item.Audit.IsDeleted);

        var byProvider = await sender.Send(new GetAdminFixturesQuery(
            new PaginationParams(1, 10),
            new AdminFixtureFilters(ProviderKey: "thesportsdb", ProviderId: "fx-1")));
        byProvider.Value.Items.Should().ContainSingle().Which.Id.Should().Be(seed.FixtureProvider.Id);

        var byProviderKey = await sender.Send(new GetAdminFixturesQuery(
            new PaginationParams(1, 10),
            new AdminFixtureFilters(ProviderKey: "thesportsdb")));
        byProviderKey.Value.Items.Select(item => item.Id).Should().BeEquivalentTo([seed.FixtureProvider.Id]);

        // Provider keys are matched exactly: a part of a key is not a supported provider.
        var byPartialProviderKey = await sender.Send(new GetAdminFixturesQuery(
            new PaginationParams(1, 10),
            new AdminFixtureFilters(ProviderKey: "sportsdb")));
        byPartialProviderKey.IsFailure.Should().BeTrue();

        var localOnly = await sender.Send(new GetAdminFixturesQuery(
            new PaginationParams(1, 10),
            new AdminFixtureFilters(SyncStates: [SyncState.LocalOnly])));
        localOnly.Value.Items.Select(item => item.Id).Should().BeEquivalentTo(
            [seed.FixtureCancelled.Id, seed.FixtureManual.Id]);

        var fromProvider = await sender.Send(new GetAdminFixturesQuery(
            new PaginationParams(1, 10),
            new AdminFixtureFilters(SyncStates: [SyncState.Synced, SyncState.ManuallyLocked])));
        fromProvider.Value.Items.Select(item => item.Id).Should().BeEquivalentTo([seed.FixtureProvider.Id]);

        var manuallyLocked = await sender.Send(new GetAdminFixturesQuery(
            new PaginationParams(1, 10),
            new AdminFixtureFilters(SyncStates: [SyncState.ManuallyLocked])));
        manuallyLocked.Value.TotalCount.Should().Be(0);

        var byManualEdit = await sender.Send(new GetAdminFixturesQuery(
            new PaginationParams(1, 10),
            new AdminFixtureFilters(IsManuallyEdited: false)));
        byManualEdit.Value.Items.Select(item => item.Id).Should().BeEquivalentTo([seed.FixtureProvider.Id]);

        var byStatus = await sender.Send(new GetAdminFixturesQuery(
            new PaginationParams(1, 10),
            new AdminFixtureFilters(Statuses: [FixtureStatus.Cancelled, FixtureStatus.Postponed])));
        byStatus.Value.Items.Should().ContainSingle().Which.Status.Should().Be(FixtureStatus.Cancelled);

        var bySearch = await sender.Send(new GetAdminFixturesQuery(
            new PaginationParams(1, 10),
            new AdminFixtureFilters(SearchTerm: "derby")));
        bySearch.Value.Items.Should().ContainSingle().Which.Id.Should().Be(seed.FixtureProvider.Id);

        var wildcardSearch = await sender.Send(new GetAdminFixturesQuery(
            new PaginationParams(1, 10),
            new AdminFixtureFilters(SearchTerm: "%")));
        wildcardSearch.Value.TotalCount.Should().Be(0);

        var page = await sender.Send(new GetAdminFixturesQuery(new PaginationParams(2, 2), new AdminFixtureFilters()));
        page.Value.Items.Should().ContainSingle().Which.Id.Should().Be(seed.FixtureProvider.Id);
        page.Value.HasNextPage.Should().BeFalse();
    }

    [Fact]
    public async Task GetAdminFixtureDetails_ShouldExposeSyncAuditRelationsAndDeletedFixtures()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_FixtureDetails");
        var seed = await SeedAsync(provider);
        var sender = provider.GetRequiredService<ISender>();

        var details = await sender.Send(new GetAdminFixtureDetailsQuery(seed.FixtureProvider.Id));
        details.IsSuccess.Should().BeTrue();
        details.Value.Sync.Should().Be(new AdminFixtureSyncReadModel(
            new ExternalProviderReadModel("thesportsdb", "TheSportsDB", "fx-1"), false, SyncState.Synced));
        details.Value.Sport.Should().Be(new AdminFixtureSportReadModel(seed.SportFootball.Id, "Football", false));
        details.Value.League.Should().Be(new AdminFixtureLeagueReadModel(seed.LeagueProvider.Id, "Premier League", true, false));
        details.Value.Season.Should().Be(new AdminFixtureSeasonReadModel(seed.SeasonCurrent.Id, "2026/27", true, false));
        details.Value.Venue!.Id.Should().Be(seed.VenueResolved.Id);
        details.Value.Venue.GeocodingStatus.Should().Be(GeocodingStatus.Resolved);
        details.Value.Venue.Latitude.Should().BeApproximately(52.2297, 0.0001);

        var manual = await sender.Send(new GetAdminFixtureDetailsQuery(seed.FixtureManual.Id));
        manual.Value.Sync.State.Should().Be(SyncState.LocalOnly);
        manual.Value.League!.IsDeleted.Should().BeTrue();
        manual.Value.Venue.Should().BeNull();

        var deleted = await sender.Send(new GetAdminFixtureDetailsQuery(seed.FixtureDeleted.Id));
        deleted.IsSuccess.Should().BeTrue();
        deleted.Value.Audit.IsDeleted.Should().BeTrue();

        var missing = await sender.Send(new GetAdminFixtureDetailsQuery(FixtureId.New()));
        missing.IsFailure.Should().BeTrue();
        missing.Error.Code.Should().Be("Fixture.NotFound");
    }

    [Fact]
    public async Task GetAdminLeagues_ShouldExposeFlagsAndFilter()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_Leagues");
        var seed = await SeedAsync(provider);
        var sender = provider.GetRequiredService<ISender>();

        var active = await sender.Send(new GetAdminLeaguesQuery(new PaginationParams(1, 10), new AdminLeagueFilters(SportId: seed.SportFootball.Id)));
        active.IsSuccess.Should().BeTrue();
        active.Value.Items.Should().ContainSingle();

        var item = active.Value.Items[0];
        item.Id.Should().Be(seed.LeagueProvider.Id);
        item.IsMonitored.Should().BeTrue();
        item.IsManuallyEdited.Should().BeFalse();
        item.SyncState.Should().Be(SyncState.Synced);
        item.SportName.Should().Be("Football");
        item.CurrentSeasonName.Should().Be("2026/27");
        item.SeasonsCount.Should().Be(2);
        item.ExternalProvider.Should().Be(new ExternalProviderReadModel("thesportsdb", "TheSportsDB", "league-1"));

        var withDeleted = await sender.Send(new GetAdminLeaguesQuery(
            new PaginationParams(1, 10),
            new AdminLeagueFilters(SportId: seed.SportFootball.Id, IncludeDeleted: true)));
        withDeleted.Value.TotalCount.Should().Be(2);

        var manuallyEdited = await sender.Send(new GetAdminLeaguesQuery(
            new PaginationParams(1, 10),
            new AdminLeagueFilters(SportId: seed.SportFootball.Id, IsManuallyEdited: true, IncludeDeleted: true)));
        manuallyEdited.Value.Items.Should().ContainSingle().Which.Id.Should().Be(seed.LeagueManualDeleted.Id);

        var notMonitored = await sender.Send(new GetAdminLeaguesQuery(
            new PaginationParams(1, 10),
            new AdminLeagueFilters(SportId: seed.SportFootball.Id, IsMonitored: false)));
        notMonitored.Value.TotalCount.Should().Be(0);

        var byProviderKey = await sender.Send(new GetAdminLeaguesQuery(
            new PaginationParams(1, 10),
            new AdminLeagueFilters(SportId: seed.SportFootball.Id, ProviderKey: "thesportsdb", IncludeDeleted: true)));
        byProviderKey.Value.Items.Should().ContainSingle().Which.Id.Should().Be(seed.LeagueProvider.Id);
    }

    [Fact]
    public async Task GetAdminLeagueDetails_ShouldReturnAllSeasonsWithStatuses()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_LeagueDetails");
        var seed = await SeedAsync(provider);
        var sender = provider.GetRequiredService<ISender>();

        var details = await sender.Send(new GetAdminLeagueDetailsQuery(seed.LeagueProvider.Id));
        details.IsSuccess.Should().BeTrue();
        details.Value.ExternalProvider.Should().Be(new ExternalProviderReadModel("thesportsdb", "TheSportsDB", "league-1"));
        details.Value.Sport.Should().Be(new AdminLeagueSportReadModel(seed.SportFootball.Id, "Football", false));
        details.Value.Seasons.Select(season => season.Id).Should().BeEquivalentTo(
            [seed.SeasonCurrent.Id, seed.SeasonPrevious.Id, seed.SeasonDeleted.Id]);

        var current = details.Value.Seasons[0];
        current.Id.Should().Be(seed.SeasonCurrent.Id);
        current.IsCurrent.Should().BeTrue();
        current.FixturesCount.Should().Be(1);
        details.Value.Seasons.Single(season => season.Id == seed.SeasonDeleted.Id).Audit.IsDeleted.Should().BeTrue();

        var deletedLeague = await sender.Send(new GetAdminLeagueDetailsQuery(seed.LeagueManualDeleted.Id));
        deletedLeague.IsSuccess.Should().BeTrue();
        deletedLeague.Value.Audit.IsDeleted.Should().BeTrue();
        deletedLeague.Value.SyncState.Should().Be(SyncState.LocalOnly);
        deletedLeague.Value.Seasons.Should().BeEmpty();

        var missing = await sender.Send(new GetAdminLeagueDetailsQuery(LeagueId.New()));
        missing.IsFailure.Should().BeTrue();
        missing.Error.Code.Should().Be("League.NotFound");
    }

    [Fact]
    public async Task GetAdminSports_ShouldCountLeaguesAndFilter()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_Sports");
        var seed = await SeedAsync(provider);
        var sender = provider.GetRequiredService<ISender>();

        var sportBasketball = Sport.Create("Basketball", TestProviders.Ref("sport-2", "thesportsdb")).Value;
        var sportDeleted = Sport.Create("Zeta Deleted Sport").Value;
        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            db.AddRange(sportBasketball, sportDeleted);
            await db.SaveChangesAsync();
            sportDeleted.Delete();
            await db.SaveChangesAsync();
        }

        // Database initialization seeds provider sports, so assertions target the sports created here.
        var active = await sender.Send(new GetAdminSportsQuery(new PaginationParams(1, 100), new AdminSportFilters()));
        active.IsSuccess.Should().BeTrue();
        active.Value.TotalCount.Should().Be(active.Value.Items.Count);
        active.Value.Items.Select(item => item.Name).Should().BeInAscendingOrder(StringComparer.OrdinalIgnoreCase);
        active.Value.Items.Select(item => item.Id).Should().Contain([seed.SportFootball.Id, sportBasketball.Id])
            .And.NotContain(sportDeleted.Id);

        var football = active.Value.Items.Single(item => item.Id == seed.SportFootball.Id);
        football.LeaguesCount.Should().Be(1);
        football.MonitoredLeaguesCount.Should().Be(1);
        football.ExternalProvider.Should().BeNull();
        football.Audit.IsDeleted.Should().BeFalse();

        var basketball = active.Value.Items.Single(item => item.Id == sportBasketball.Id);
        basketball.LeaguesCount.Should().Be(0);
        basketball.MonitoredLeaguesCount.Should().Be(0);
        basketball.ExternalProvider.Should().Be(new ExternalProviderReadModel("thesportsdb", "TheSportsDB", "sport-2"));

        var bySearch = await sender.Send(new GetAdminSportsQuery(
            new PaginationParams(1, 10),
            new AdminSportFilters(SearchTerm: "footb")));
        bySearch.Value.Items.Should().ContainSingle().Which.Id.Should().Be(seed.SportFootball.Id);

        var byProvider = await sender.Send(new GetAdminSportsQuery(
            new PaginationParams(1, 100),
            new AdminSportFilters(ProviderKey: "thesportsdb")));
        byProvider.Value.Items.Should().OnlyContain(item => item.ExternalProvider!.Key == "thesportsdb");
        byProvider.Value.Items.Select(item => item.Id).Should().Contain(sportBasketball.Id)
            .And.NotContain(seed.SportFootball.Id);

        var withDeleted = await sender.Send(new GetAdminSportsQuery(
            new PaginationParams(1, 100),
            new AdminSportFilters(IncludeDeleted: true)));
        withDeleted.Value.TotalCount.Should().Be(active.Value.TotalCount + 1);
        withDeleted.Value.Items.Single(item => item.Id == sportDeleted.Id).Audit.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task GetAdminSportDetails_ShouldCountLeaguesAndIncludeDeleted()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_SportDetails");
        var seed = await SeedAsync(provider);
        var sender = provider.GetRequiredService<ISender>();

        // Deleting a sport deletes its leagues as well.
        var sportDeleted = Sport.Create("Deleted Sport", TestProviders.Ref("sport-9", "thesportsdb")).Value;
        var leagueOfDeletedSport = League.CreateManually(sportDeleted.Id, "Deleted Sport League", null).Value;
        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            db.AddRange(sportDeleted, leagueOfDeletedSport);
            await db.SaveChangesAsync();
            sportDeleted.Delete();
            leagueOfDeletedSport.Delete();
            await db.SaveChangesAsync();
        }

        // The deleted league of the sport is not counted.
        var football = await sender.Send(new GetAdminSportDetailsQuery(seed.SportFootball.Id));
        football.IsSuccess.Should().BeTrue();
        football.Value.Id.Should().Be(seed.SportFootball.Id);
        football.Value.Name.Should().Be("Football");
        football.Value.ExternalProvider.Should().BeNull();
        football.Value.LeaguesCount.Should().Be(1);
        football.Value.MonitoredLeaguesCount.Should().Be(1);
        football.Value.Audit.IsDeleted.Should().BeFalse();

        var deleted = await sender.Send(new GetAdminSportDetailsQuery(sportDeleted.Id));
        deleted.IsSuccess.Should().BeTrue();
        deleted.Value.ExternalProvider.Should().Be(new ExternalProviderReadModel("thesportsdb", "TheSportsDB", "sport-9"));
        deleted.Value.Audit.IsDeleted.Should().BeTrue();
        deleted.Value.Audit.DeletedOn.Should().NotBeNull();
        // The leagues deleted with the sport are counted, like the leagues listed for it.
        deleted.Value.LeaguesCount.Should().Be(1);
        deleted.Value.MonitoredLeaguesCount.Should().Be(0);

        var missing = await sender.Send(new GetAdminSportDetailsQuery(SportId.New()));
        missing.IsFailure.Should().BeTrue();
        missing.Error.Code.Should().Be("Sport.NotFound");
    }

    [Fact]
    public async Task GetAdminVenues_ShouldFilterByMissingCoordinatesAndGeocodingErrors()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_Venues");
        var seed = await SeedAsync(provider);
        var sender = provider.GetRequiredService<ISender>();

        var all = await sender.Send(new GetAdminVenuesQuery(new PaginationParams(1, 10), new AdminVenueFilters()));
        all.IsSuccess.Should().BeTrue();
        all.Value.Items.Select(item => item.Id).Should().Equal(
            seed.VenueFailed.Id,
            seed.VenueResolved.Id,
            seed.VenueNotFound.Id,
            seed.VenuePending.Id);

        var resolved = all.Value.Items.Single(item => item.Id == seed.VenueResolved.Id);
        resolved.FixturesCount.Should().Be(1);
        resolved.Latitude.Should().BeApproximately(52.2297, 0.0001);
        resolved.GeocodingStatus.Should().Be(GeocodingStatus.Resolved);
        resolved.SyncState.Should().Be(SyncState.LocalOnly);

        var missingCoordinates = await sender.Send(new GetAdminVenuesQuery(
            new PaginationParams(1, 10),
            new AdminVenueFilters(HasCoordinates: false)));
        missingCoordinates.Value.Items.Select(item => item.Id).Should().BeEquivalentTo(
            [seed.VenueFailed.Id, seed.VenueNotFound.Id, seed.VenuePending.Id]);

        var geocodingErrors = await sender.Send(new GetAdminVenuesQuery(
            new PaginationParams(1, 10),
            new AdminVenueFilters(GeocodingStatuses: [GeocodingStatus.NotFound, GeocodingStatus.Failed])));
        geocodingErrors.Value.Items.Select(item => item.Id).Should().Equal(seed.VenueFailed.Id, seed.VenueNotFound.Id);
        geocodingErrors.Value.Items[0].GeocodingErrorCode.Should().Be("Geocoding.HttpError");
        geocodingErrors.Value.Items[0].LastGeocodingAttemptOn.Should().Be(Now);

        var byCity = await sender.Send(new GetAdminVenuesQuery(
            new PaginationParams(1, 10),
            new AdminVenueFilters(City: "Warsaw")));
        byCity.Value.Items.Should().ContainSingle().Which.Id.Should().Be(seed.VenueResolved.Id);

        var withDeleted = await sender.Send(new GetAdminVenuesQuery(
            new PaginationParams(1, 10),
            new AdminVenueFilters(IncludeDeleted: true)));
        withDeleted.Value.TotalCount.Should().Be(5);
    }

    [Fact]
    public async Task GetAdminVenueDetails_ShouldReturnFullAddressAndGeocodingInfo()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_VenueDetails");
        var seed = await SeedAsync(provider);
        var sender = provider.GetRequiredService<ISender>();

        var originalTimeProvider = SystemTimeProvider.Provider;
        SystemTimeProvider.Provider = new FixedTimeProvider(Now);
        try
        {
            var resolved = await sender.Send(new GetAdminVenueDetailsQuery(seed.VenueResolved.Id));
            resolved.IsSuccess.Should().BeTrue();
            resolved.Value.Address.Should().Be(new AdminVenueAddressReadModel("ul. Pilsudskiego 1", "Warsaw", "Poland"));
            resolved.Value.Coordinates!.Latitude.Should().BeApproximately(52.2297, 0.0001);
            resolved.Value.Geocoding.Status.Should().Be(GeocodingStatus.Resolved);
            resolved.Value.SyncState.Should().Be(SyncState.LocalOnly);
            resolved.Value.FixturesCount.Should().Be(1);
            resolved.Value.NextFixtureStartDate.Should().Be(seed.FixtureProvider.StartDate);

            var failed = await sender.Send(new GetAdminVenueDetailsQuery(seed.VenueFailed.Id));
            failed.Value.Coordinates.Should().BeNull();
            failed.Value.Address.Should().Be(new AdminVenueAddressReadModel(null, "Gdansk", "Poland"));
            failed.Value.Geocoding.Should().Be(new AdminVenueGeocodingReadModel(GeocodingStatus.Failed, "Geocoding.HttpError", Now));
            failed.Value.ExternalProvider.Should().Be(new ExternalProviderReadModel("thesportsdb", "TheSportsDB", "v-2"));
            failed.Value.NextFixtureStartDate.Should().BeNull();

            var pending = await sender.Send(new GetAdminVenueDetailsQuery(seed.VenuePending.Id));
            pending.Value.Address.Should().BeNull();

            var deleted = await sender.Send(new GetAdminVenueDetailsQuery(seed.VenueDeleted.Id));
            deleted.IsSuccess.Should().BeTrue();
            deleted.Value.Audit.IsDeleted.Should().BeTrue();

            var missing = await sender.Send(new GetAdminVenueDetailsQuery(VenueId.New()));
            missing.IsFailure.Should().BeTrue();
            missing.Error.Code.Should().Be("Venue.NotFound");
        }
        finally
        {
            SystemTimeProvider.Provider = originalTimeProvider;
        }
    }

    private static async Task<SeedData> SeedAsync(ServiceProvider provider)
    {
        var originalTimeProvider = SystemTimeProvider.Provider;
        SystemTimeProvider.Provider = new FixedTimeProvider(Now);

        try
        {
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();

            var sportFootball = Sport.Create("Football").Value;

            var leagueProvider = League.CreateFromProvider(
                sportFootball.Id, "Premier League", "England", TestProviders.Ref("league-1", "thesportsdb")).Value;
            var leagueManualDeleted = League.CreateManually(sportFootball.Id, "Local League", "Poland").Value;

            var seasonCurrent = Season.Create(leagueProvider.Id, "2026/27").Value;
            seasonCurrent.MarkAsCurrent();
            var seasonPrevious = Season.Create(leagueProvider.Id, "2025/26").Value;
            var seasonDeleted = Season.Create(leagueProvider.Id, "Deleted Season").Value;

            var venueResolved = Venue.CreateManually(
                "National Stadium",
                Address.Create("ul. Pilsudskiego 1", "Warsaw", "Poland").Value,
                Coordinates.Create(52.2297, 21.0122).Value).Value;
            var venueFailed = Venue.CreateFromProvider(
                "Arena",
                TestProviders.Ref("v-2", "thesportsdb"),
                Address.Create(null, "Gdansk", "Poland").Value).Value;
            venueFailed.MarkGeocodingFailed(GeocodingStatus.Failed, "Geocoding.HttpError");
            var venueNotFound = Venue.CreateFromProvider(
                "Old Ground",
                TestProviders.Ref("v-3", "thesportsdb"),
                Address.Create(null, "Lodz", "Poland").Value).Value;
            venueNotFound.MarkGeocodingFailed(GeocodingStatus.NotFound, "Geocoding.NotFound");
            var venuePending = Venue.CreateManually("Pending Hall").Value;
            var venueDeleted = Venue.CreateManually("Zeta Deleted Hall").Value;

            var fixtureProvider = Fixture.CreateFromProvider(
                sportFootball.Id,
                leagueProvider.Id,
                seasonCurrent.Id,
                "Derby Match",
                new DateTimeOffset(2026, 10, 1, 18, 0, 0, TimeSpan.Zero),
                TestProviders.Ref("fx-1", "thesportsdb")).Value;
            fixtureProvider.AssignVenue(venueResolved.Id);

            var fixtureManual = Fixture.CreateManually(
                sportFootball.Id,
                leagueManualDeleted.Id,
                null,
                "Local Match",
                new DateTimeOffset(2026, 10, 2, 18, 0, 0, TimeSpan.Zero)).Value;

            var fixtureCancelled = Fixture.CreateManually(
                sportFootball.Id,
                null,
                null,
                "Cancelled Match",
                new DateTimeOffset(2026, 10, 3, 18, 0, 0, TimeSpan.Zero)).Value;
            fixtureCancelled.ChangeStatus(FixtureStatus.Cancelled);

            var fixtureDeleted = Fixture.CreateManually(
                sportFootball.Id,
                null,
                null,
                "Deleted Match",
                new DateTimeOffset(2026, 10, 4, 18, 0, 0, TimeSpan.Zero)).Value;
            fixtureDeleted.Delete();

            db.AddRange(
                sportFootball,
                leagueProvider,
                leagueManualDeleted,
                seasonCurrent,
                seasonPrevious,
                seasonDeleted,
                venueResolved,
                venueFailed,
                venueNotFound,
                venuePending,
                venueDeleted,
                fixtureProvider,
                fixtureManual,
                fixtureCancelled,
                fixtureDeleted);

            await db.SaveChangesAsync();

            leagueManualDeleted.Delete();
            seasonDeleted.Delete();
            venueDeleted.Delete();
            await db.SaveChangesAsync();

            return new SeedData(
                sportFootball,
                leagueProvider,
                leagueManualDeleted,
                seasonCurrent,
                seasonPrevious,
                seasonDeleted,
                venueResolved,
                venueFailed,
                venueNotFound,
                venuePending,
                venueDeleted,
                fixtureProvider,
                fixtureManual,
                fixtureCancelled,
                fixtureDeleted);
        }
        finally
        {
            SystemTimeProvider.Provider = originalTimeProvider;
        }
    }

    private sealed record SeedData(
        Sport SportFootball,
        League LeagueProvider,
        League LeagueManualDeleted,
        Season SeasonCurrent,
        Season SeasonPrevious,
        Season SeasonDeleted,
        Venue VenueResolved,
        Venue VenueFailed,
        Venue VenueNotFound,
        Venue VenuePending,
        Venue VenueDeleted,
        Fixture FixtureProvider,
        Fixture FixtureManual,
        Fixture FixtureCancelled,
        Fixture FixtureDeleted);

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
