using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Domain.Time;
using Sporeo.Fixtures.Application.Common.ReadModels;
using Sporeo.Fixtures.Application.Dashboard.Queries.GetAdminDashboard;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Seasons;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.Enums;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

[Collection(FixturesPostgresCollection.Name)]
public sealed class AdminDashboardPostgresTests
{
    private const string DatabaseName = "SporeoFixturesAdminDashboardTests";
    private static readonly DateTimeOffset Now = new(2026, 9, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Future = new(2026, 10, 1, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task GetAdminDashboard_ShouldAggregateNonDeletedRecords()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_Aggregates");
        var sender = provider.GetRequiredService<ISender>();

        // The initialized database already holds reference catalog data, so counts are asserted as increments.
        var baseline = (await SendAtNowAsync(sender, new GetAdminDashboardQuery())).Value.Counters;
        var seed = await SeedAsync(provider);

        var result = await SendAtNowAsync(sender, new GetAdminDashboardQuery(RecentFixturesLimit: 2));

        result.IsSuccess.Should().BeTrue();
        result.Value.GeneratedOn.Should().Be(Now);
        result.Value.Counters.Should().Be(baseline with
        {
            Fixtures = baseline.Fixtures + 6,
            UpcomingFixtures = baseline.UpcomingFixtures + 4,
            Sports = baseline.Sports + 2,
            Leagues = baseline.Leagues + 2,
            Seasons = baseline.Seasons + 1,
            MonitoredLeagues = baseline.MonitoredLeagues + 1,
            VenuesNeedingReview = baseline.VenuesNeedingReview + 2,
            ManuallyLockedFixtures = baseline.ManuallyLockedFixtures + 1,
            PostponedOrCancelledFixtures = baseline.PostponedOrCancelledFixtures + 2
        });

        result.Value.FixturesBySport.Should().NotContain(sport => sport.SportName == "Curling");
        result.Value.FixturesBySport
            .Where(sport => sport.SportId == seed.SportFootball.Id || sport.SportId == seed.SportTennis.Id)
            .Should().Equal(
                new AdminDashboardSportFixturesReadModel(seed.SportFootball.Id, "Football", 6, 4),
                new AdminDashboardSportFixturesReadModel(seed.SportTennis.Id, "Tennis", 0, 0));
    }

    [Fact]
    public async Task GetAdminDashboard_ShouldReturnMostRecentlyChangedFixturesFirst()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_Recent");
        var seed = await SeedAsync(provider);
        var sender = provider.GetRequiredService<ISender>();

        var result = await SendAtNowAsync(sender, new GetAdminDashboardQuery(RecentFixturesLimit: 2));

        // The deleted fixture was changed last but must not be listed.
        result.Value.RecentFixtures.Should().Equal(
            new AdminDashboardRecentFixtureReadModel(
                seed.FixturePast.Id,
                "Past Match",
                new DateTimeOffset(2026, 8, 1, 18, 0, 0, TimeSpan.Zero),
                FixtureStatus.Scheduled,
                "Football",
                "Premier League",
                SyncState.Synced,
                Now.AddHours(2)),
            new AdminDashboardRecentFixtureReadModel(
                seed.FixtureLocked.Id,
                "Corrected Match",
                Future,
                FixtureStatus.Scheduled,
                "Football",
                "Premier League",
                SyncState.ManuallyLocked,
                Now.AddHours(1)));

        var all = await SendAtNowAsync(sender, new GetAdminDashboardQuery(RecentFixturesLimit: 20));
        all.Value.RecentFixtures.Should().HaveCount(6)
            .And.NotContain(fixture => fixture.Id == seed.FixtureDeleted.Id);
        all.Value.RecentFixtures.Should().Contain(fixture => fixture.Id == seed.FixtureLocal.Id
            && fixture.LeagueName == null
            && fixture.SyncState == SyncState.LocalOnly
            && fixture.LastChangedOn == Now);
    }

    [Fact]
    public async Task GetAdminDashboard_WithoutFixtures_ShouldReturnZeroFixtureCounts()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_NoFixtures");
        var sender = provider.GetRequiredService<ISender>();

        var result = await SendAtNowAsync(sender, new GetAdminDashboardQuery());

        result.IsSuccess.Should().BeTrue();
        result.Value.Counters.Fixtures.Should().Be(0);
        result.Value.Counters.UpcomingFixtures.Should().Be(0);
        result.Value.Counters.ManuallyLockedFixtures.Should().Be(0);
        result.Value.Counters.PostponedOrCancelledFixtures.Should().Be(0);
        result.Value.RecentFixtures.Should().BeEmpty();
        result.Value.FixturesBySport.Should().HaveCount(result.Value.Counters.Sports)
            .And.OnlyContain(sport => sport.Fixtures == 0 && sport.UpcomingFixtures == 0);
    }

    [Fact]
    public async Task GetAdminDashboard_WithLimitOutOfRange_ShouldReturnValidationError()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_Validation");
        var sender = provider.GetRequiredService<ISender>();

        var result = await sender.Send(new GetAdminDashboardQuery(RecentFixturesLimit: 0));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().BeOfType<Sporeo.BuildingBlocks.Domain.Results.ValidationError>()
            .Which.Errors.Should().ContainSingle()
            .Which.Code.Should().Be("AdminDashboard.RecentFixturesLimitOutOfRange");
    }

    private static async Task<TResult> SendAtNowAsync<TResult>(ISender sender, MediatR.IRequest<TResult> request)
    {
        var originalTimeProvider = SystemTimeProvider.Provider;
        SystemTimeProvider.Provider = new FixedTimeProvider(Now);

        try
        {
            return await sender.Send(request);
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
            var sportTennis = Sport.Create("Tennis").Value;
            var sportDeleted = Sport.Create("Curling").Value;

            var leagueMonitored = League.CreateFromProvider(
                sportFootball.Id, "Premier League", "England", TestProviders.Ref("league-1", "thesportsdb")).Value;
            var leagueLocal = League.CreateManually(sportFootball.Id, "Local League", "Poland").Value;
            var leagueDeleted = League.CreateManually(sportFootball.Id, "Deleted League", "Poland").Value;

            var season = Season.Create(leagueMonitored.Id, "2026/27").Value;
            var seasonDeleted = Season.Create(leagueMonitored.Id, "Deleted Season").Value;

            var venueResolved = Venue.CreateManually(
                "National Stadium",
                Address.Create("ul. Pilsudskiego 1", "Warsaw", "Poland").Value,
                Coordinates.Create(52.2297, 21.0122).Value).Value;
            var venuePending = Venue.CreateManually("Pending Hall").Value;
            var venueNotFound = Venue.CreateFromProvider(
                "Old Ground",
                TestProviders.Ref("v-3", "thesportsdb"),
                Address.Create(null, "Lodz", "Poland").Value).Value;
            venueNotFound.MarkGeocodingFailed(GeocodingStatus.NotFound, "Geocoding.NotFound");
            var venueDeleted = Venue.CreateManually("Deleted Hall").Value;

            var fixtureUpcoming = CreateProviderFixture(sportFootball, leagueMonitored, season, "Upcoming Match", Future, "fx-1");
            var fixtureLocked = CreateProviderFixture(sportFootball, leagueMonitored, season, "Locked Match", Future, "fx-2");
            var fixturePostponed = CreateProviderFixture(
                sportFootball, leagueMonitored, season, "Postponed Match", Future, "fx-3", FixtureStatus.Postponed);
            var fixturePast = CreateProviderFixture(
                sportFootball, leagueMonitored, season, "Past Match", new DateTimeOffset(2026, 8, 1, 18, 0, 0, TimeSpan.Zero), "fx-4");

            var fixtureLocal = Fixture.CreateManually(sportFootball.Id, null, null, "Local Match", Future).Value;
            var fixtureCancelled = Fixture.CreateManually(sportFootball.Id, null, null, "Cancelled Match", Future).Value;
            fixtureCancelled.ChangeStatusManually(FixtureStatus.Cancelled);
            var fixtureDeleted = Fixture.CreateManually(sportFootball.Id, null, null, "Deleted Match", Future).Value;

            db.AddRange(
                sportFootball,
                sportTennis,
                sportDeleted,
                leagueMonitored,
                leagueLocal,
                leagueDeleted,
                season,
                seasonDeleted,
                venueResolved,
                venuePending,
                venueNotFound,
                venueDeleted,
                fixtureUpcoming,
                fixtureLocked,
                fixturePostponed,
                fixturePast,
                fixtureLocal,
                fixtureCancelled,
                fixtureDeleted);
            await db.SaveChangesAsync();

            sportDeleted.Delete();
            leagueDeleted.Delete();
            seasonDeleted.Delete();
            venueDeleted.Delete();
            await db.SaveChangesAsync();

            SystemTimeProvider.Provider = new FixedTimeProvider(Now.AddHours(1));
            fixtureLocked.CorrectManually("Corrected Match", Future, null);
            await db.SaveChangesAsync();

            SystemTimeProvider.Provider = new FixedTimeProvider(Now.AddHours(2));
            fixturePast.SyncFromProvider(
                fixturePast.SportId,
                fixturePast.LeagueId,
                fixturePast.SeasonId,
                fixturePast.Name,
                fixturePast.StartDate,
                fixturePast.Status,
                venueResolved.Id);
            await db.SaveChangesAsync();

            SystemTimeProvider.Provider = new FixedTimeProvider(Now.AddHours(3));
            fixtureDeleted.Delete();
            await db.SaveChangesAsync();

            return new SeedData(sportFootball, sportTennis, fixtureLocked, fixturePast, fixtureLocal, fixtureDeleted);
        }
        finally
        {
            SystemTimeProvider.Provider = originalTimeProvider;
        }
    }

    private static Fixture CreateProviderFixture(
        Sport sport,
        League league,
        Season season,
        string name,
        DateTimeOffset startDate,
        string providerId,
        FixtureStatus status = FixtureStatus.Scheduled) =>
        Fixture.CreateFromProvider(sport.Id, league.Id, season.Id, name, startDate, TestProviders.Ref(providerId, "thesportsdb"), status).Value;

    private sealed record SeedData(
        Sport SportFootball,
        Sport SportTennis,
        Fixture FixtureLocked,
        Fixture FixturePast,
        Fixture FixtureLocal,
        Fixture FixtureDeleted);

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
