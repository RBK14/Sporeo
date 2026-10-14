using FluentAssertions;
using Mapster;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Application.Common.ReadModels;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetAdminFixtureDetails;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetAdminFixtures;
using Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagueDetails;
using Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagues;
using Sporeo.Fixtures.Application.Sports.Queries.GetAdminSportDetails;
using Sporeo.Fixtures.Application.Sports.Queries.GetAdminSports;
using Sporeo.Fixtures.Application.Venues.Queries.GetAdminVenueDetails;
using Sporeo.Fixtures.Application.Venues.Queries.GetAdminVenues;
using Sporeo.Fixtures.Contracts.Common;
using Sporeo.Fixtures.Contracts.Fixtures.Requests;
using Sporeo.Fixtures.Contracts.Fixtures.Responses;
using Sporeo.Fixtures.Contracts.Leagues.Requests;
using Sporeo.Fixtures.Contracts.Leagues.Responses;
using Sporeo.Fixtures.Contracts.Sports.Requests;
using Sporeo.Fixtures.Contracts.Sports.Responses;
using Sporeo.Fixtures.Contracts.Venues.Requests;
using Sporeo.Fixtures.Contracts.Venues.Responses;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.Enums;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Api.Tests.Mappings;

public class AdminMappingConfigTests
{
    private static readonly TypeAdapterConfig Config = CreateConfig();

    private static readonly DateTimeOffset CreatedOn = new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

    private static TypeAdapterConfig CreateConfig()
    {
        var config = new TypeAdapterConfig();
        config.Scan(typeof(DependencyInjection).Assembly);
        return config;
    }

    [Fact]
    public void GetAdminFixturesRequest_ShouldMapToQueryWithTypedIdsAndParsedStatuses()
    {
        var sportId = Guid.NewGuid();
        var leagueId = Guid.NewGuid();
        var seasonId = Guid.NewGuid();
        var venueId = Guid.NewGuid();
        var request = new GetAdminFixturesRequest(
            PageNumber: 3,
            PageSize: 20,
            SportId: sportId,
            LeagueId: leagueId,
            SeasonId: seasonId,
            VenueId: venueId,
            DateFrom: CreatedOn,
            DateTo: CreatedOn.AddDays(7),
            Statuses: ["scheduled", "Finished"],
            ExternalProviderName: "TheSportsDB",
            ExternalProviderId: "123",
            IsManuallyEdited: true,
            IncludeDeleted: true,
            SearchTerm: "derby",
            SyncStates: ["localonly,ManuallyLocked"]);

        var query = request.Adapt<GetAdminFixturesQuery>(Config);

        query.Pagination.Should().Be(new PaginationParams(3, 20));
        query.Filters.SportId.Should().Be(SportId.FromValue(sportId));
        query.Filters.LeagueId.Should().Be(LeagueId.FromValue(leagueId));
        query.Filters.SeasonId.Should().Be(SeasonId.FromValue(seasonId));
        query.Filters.VenueId.Should().Be(VenueId.FromValue(venueId));
        query.Filters.DateFrom.Should().Be(CreatedOn);
        query.Filters.DateTo.Should().Be(CreatedOn.AddDays(7));
        query.Filters.Statuses.Should().Equal(FixtureStatus.Scheduled, FixtureStatus.Finished);
        query.Filters.ExternalProviderName.Should().Be("TheSportsDB");
        query.Filters.ExternalProviderId.Should().Be("123");
        query.Filters.IsManuallyEdited.Should().BeTrue();
        query.Filters.IncludeDeleted.Should().BeTrue();
        query.Filters.SearchTerm.Should().Be("derby");
        query.Filters.SyncStates.Should().Equal(SyncState.LocalOnly, SyncState.ManuallyLocked);
    }

    [Fact]
    public void GetAdminFixturesRequest_WithoutFilters_ShouldMapToEmptyFilters()
    {
        var query = new GetAdminFixturesRequest().Adapt<GetAdminFixturesQuery>(Config);

        query.Pagination.Should().Be(new PaginationParams(1, 10));
        query.Filters.SportId.Should().BeNull();
        query.Filters.Statuses.Should().BeNull();
        query.Filters.SyncStates.Should().BeNull();
        query.Filters.IncludeDeleted.Should().BeFalse();
    }

    [Fact]
    public void AdminFixtureListItem_ShouldMapEnumsAsNamesAndNestedModels()
    {
        var fixtureId = FixtureId.New();
        var source = new PagedResult<AdminFixtureListItemReadModel>(
            [
                new AdminFixtureListItemReadModel(
                    fixtureId,
                    "Derby",
                    CreatedOn.AddDays(1),
                    FixtureStatus.Postponed,
                    "Soccer",
                    "Premier League",
                    "2025-2026",
                    null,
                    new ExternalProviderReadModel("thesportsdb", "TheSportsDB", "42"),
                    true,
                    SyncState.ManuallyLocked,
                    new AuditInfoReadModel(CreatedOn, null, false, null))
            ],
            totalCount: 1,
            new PaginationParams(1, 10));

        var response = source.Adapt<PagedResponse<AdminFixtureListItemResponse>>(Config);

        response.TotalCount.Should().Be(1);
        var item = response.Items.Should().ContainSingle().Subject;
        item.Id.Should().Be(fixtureId.Value);
        item.Status.Should().Be("Postponed");
        item.SyncState.Should().Be("ManuallyLocked");
        item.VenueName.Should().BeNull();
        item.ExternalProvider.Should().Be(new ExternalProviderResponse("thesportsdb", "TheSportsDB", "42"));
        item.Audit.Should().Be(new AuditInfoResponse(CreatedOn, null, false, null));
    }

    [Fact]
    public void AdminFixtureDetails_ShouldMapRelationsAndSyncState()
    {
        var fixtureId = FixtureId.New();
        var sportId = SportId.New();
        var venueId = VenueId.New();
        var deletedOn = CreatedOn.AddDays(2);
        var source = new AdminFixtureDetailsReadModel(
            fixtureId,
            "Derby",
            CreatedOn.AddDays(1),
            FixtureStatus.Cancelled,
            new AdminFixtureSyncReadModel(null, false, SyncState.LocalOnly),
            new AuditInfoReadModel(CreatedOn, CreatedOn.AddHours(1), true, deletedOn),
            new AdminFixtureSportReadModel(sportId, "Soccer", false),
            null,
            null,
            new AdminFixtureVenueReadModel(venueId, "Arena", "Main 1", "Warsaw", "Poland", 52.2, 21.0, GeocodingStatus.Resolved, false));

        var response = source.Adapt<AdminFixtureDetailsResponse>(Config);

        response.Id.Should().Be(fixtureId.Value);
        response.Status.Should().Be("Cancelled");
        response.Sync.Should().Be(new AdminFixtureSyncResponse(null, false, "LocalOnly"));
        response.Audit.IsDeleted.Should().BeTrue();
        response.Audit.DeletedOn.Should().Be(deletedOn);
        response.Sport.Should().Be(new AdminFixtureSportResponse(sportId.Value, "Soccer", false));
        response.League.Should().BeNull();
        response.Season.Should().BeNull();
        response.Venue!.Id.Should().Be(venueId.Value);
        response.Venue.GeocodingStatus.Should().Be("Resolved");
    }

    [Fact]
    public void GetAdminLeaguesRequest_ShouldMapToQuery()
    {
        var sportId = Guid.NewGuid();
        var request = new GetAdminLeaguesRequest(2, 5, sportId, true, false, "thesportsdb", true, "liga");

        var query = request.Adapt<GetAdminLeaguesQuery>(Config);

        query.Pagination.Should().Be(new PaginationParams(2, 5));
        query.Filters.Should().Be(new AdminLeagueFilters(
            SportId.FromValue(sportId), true, false, "thesportsdb", true, "liga"));
    }

    [Fact]
    public void AdminLeagueDetails_ShouldMapSportAndSeasons()
    {
        var leagueId = LeagueId.New();
        var sportId = SportId.New();
        var seasonId = SeasonId.New();
        var source = new AdminLeagueDetailsReadModel(
            leagueId,
            "Premier League",
            "England",
            new AdminLeagueSportReadModel(sportId, "Soccer", false),
            new ExternalProviderReadModel("thesportsdb", "TheSportsDB", "4328"),
            true,
            false,
            SyncState.Synced,
            new AuditInfoReadModel(CreatedOn, null, false, null),
            [
                new AdminLeagueSeasonReadModel(
                    seasonId,
                    "2025-2026",
                    true,
                    12,
                    new AuditInfoReadModel(CreatedOn, null, false, null))
            ]);

        var response = source.Adapt<AdminLeagueDetailsResponse>(Config);

        response.Id.Should().Be(leagueId.Value);
        response.SyncState.Should().Be("Synced");
        response.Sport.Should().Be(new AdminLeagueSportResponse(sportId.Value, "Soccer", false));
        response.ExternalProvider.Should().Be(new ExternalProviderResponse("thesportsdb", "TheSportsDB", "4328"));
        var season = response.Seasons.Should().ContainSingle().Subject;
        season.Id.Should().Be(seasonId.Value);
        season.IsCurrent.Should().BeTrue();
        season.FixturesCount.Should().Be(12);
    }

    [Fact]
    public void AdminLeagueListItem_ShouldMapIdsAndSyncState()
    {
        var leagueId = LeagueId.New();
        var sportId = SportId.New();
        var source = new AdminLeagueListItemReadModel(
            leagueId, "Premier League", null, sportId, "Soccer", null, false, false,
            SyncState.LocalOnly, null, 0, new AuditInfoReadModel(CreatedOn, null, false, null));

        var response = source.Adapt<AdminLeagueListItemResponse>(Config);

        response.Id.Should().Be(leagueId.Value);
        response.SportId.Should().Be(sportId.Value);
        response.SyncState.Should().Be("LocalOnly");
    }

    [Fact]
    public void GetAdminVenuesRequest_ShouldMapToQueryWithParsedGeocodingStatuses()
    {
        var request = new GetAdminVenuesRequest(
            PageNumber: 1,
            PageSize: 50,
            HasCoordinates: false,
            GeocodingStatuses: ["notfound", "FAILED"],
            IsManuallyEdited: null,
            Country: "Poland",
            City: "Warsaw",
            IncludeDeleted: false,
            SearchTerm: "arena");

        var query = request.Adapt<GetAdminVenuesQuery>(Config);

        query.Pagination.Should().Be(new PaginationParams(1, 50));
        query.Filters.HasCoordinates.Should().BeFalse();
        query.Filters.GeocodingStatuses.Should().Equal(GeocodingStatus.NotFound, GeocodingStatus.Failed);
        query.Filters.Country.Should().Be("Poland");
        query.Filters.City.Should().Be("Warsaw");
        query.Filters.SearchTerm.Should().Be("arena");
    }

    [Fact]
    public void AdminVenueDetails_ShouldMapNestedModelsAndEnums()
    {
        var venueId = VenueId.New();
        var attemptOn = CreatedOn.AddHours(3);
        var source = new AdminVenueDetailsReadModel(
            venueId,
            "Arena",
            new AdminVenueAddressReadModel(null, "Warsaw", "Poland"),
            null,
            new AdminVenueGeocodingReadModel(GeocodingStatus.NotFound, "Geocoding.NotFound", attemptOn),
            null,
            true,
            SyncState.LocalOnly,
            3,
            null,
            new AuditInfoReadModel(CreatedOn, null, false, null));

        var response = source.Adapt<AdminVenueDetailsResponse>(Config);

        response.Id.Should().Be(venueId.Value);
        response.Address.Should().Be(new AdminVenueAddressResponse(null, "Warsaw", "Poland"));
        response.Coordinates.Should().BeNull();
        response.Geocoding.Should().Be(new AdminVenueGeocodingResponse("NotFound", "Geocoding.NotFound", attemptOn));
        response.SyncState.Should().Be("LocalOnly");
        response.FixturesCount.Should().Be(3);
    }

    [Fact]
    public void AdminVenueListItem_ShouldMapGeocodingStatusAndSyncStateAsNames()
    {
        var venueId = VenueId.New();
        var source = new AdminVenueListItemReadModel(
            venueId, "Arena", "Warsaw", "Poland", 52.2, 21.0, GeocodingStatus.Pending, null, null,
            false, SyncState.Synced, new ExternalProviderReadModel("thesportsdb", "TheSportsDB", "7"), 1,
            new AuditInfoReadModel(CreatedOn, null, false, null));

        var response = source.Adapt<AdminVenueListItemResponse>(Config);

        response.Id.Should().Be(venueId.Value);
        response.GeocodingStatus.Should().Be("Pending");
        response.SyncState.Should().Be("Synced");
        response.ExternalProvider.Should().Be(new ExternalProviderResponse("thesportsdb", "TheSportsDB", "7"));
    }

    [Fact]
    public void GetAdminSportsRequest_ShouldMapToQuery()
    {
        var request = new GetAdminSportsRequest(2, 25, "thesportsdb", true, "foot");

        var query = request.Adapt<GetAdminSportsQuery>(Config);

        query.Pagination.Should().Be(new PaginationParams(2, 25));
        query.Filters.Should().Be(new AdminSportFilters("thesportsdb", true, "foot"));
    }

    [Fact]
    public void AdminSportListItem_ShouldMapIdProviderCountsAndAudit()
    {
        var sportId = SportId.New();
        var source = new PagedResult<AdminSportListItemReadModel>(
            [
                new AdminSportListItemReadModel(
                    sportId,
                    "Football",
                    new ExternalProviderReadModel("thesportsdb", "TheSportsDB", "102"),
                    4,
                    2,
                    new AuditInfoReadModel(CreatedOn, null, false, null)),
                new AdminSportListItemReadModel(
                    SportId.New(),
                    "Local Sport",
                    null,
                    0,
                    0,
                    new AuditInfoReadModel(CreatedOn, null, true, CreatedOn))
            ],
            totalCount: 2,
            new PaginationParams(1, 10));

        var response = source.Adapt<PagedResponse<AdminSportListItemResponse>>(Config);

        response.TotalCount.Should().Be(2);
        response.Items[0].Should().Be(new AdminSportListItemResponse(
            sportId.Value,
            "Football",
            new ExternalProviderResponse("thesportsdb", "TheSportsDB", "102"),
            4,
            2,
            new AuditInfoResponse(CreatedOn, null, false, null)));
        response.Items[1].ExternalProvider.Should().BeNull();
        response.Items[1].Audit.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void AdminSportDetailsReadModel_ShouldMapToResponse()
    {
        var sportId = SportId.New();
        var source = new AdminSportDetailsReadModel(
            sportId,
            "Football",
            new ExternalProviderReadModel("thesportsdb", "TheSportsDB", "102"),
            4,
            2,
            new AuditInfoReadModel(CreatedOn, null, true, CreatedOn));

        var response = source.Adapt<AdminSportDetailsResponse>(Config);

        response.Should().Be(new AdminSportDetailsResponse(
            sportId.Value,
            "Football",
            new ExternalProviderResponse("thesportsdb", "TheSportsDB", "102"),
            4,
            2,
            new AuditInfoResponse(CreatedOn, null, true, CreatedOn)));
    }

    [Fact]
    public void GetAdminFixturesRequest_WithCommaSeparatedStatuses_ShouldMapEachStatus()
    {
        var request = new GetAdminFixturesRequest(Statuses: ["Postponed,Cancelled", " scheduled ", "cancelled"]);

        var query = request.Adapt<GetAdminFixturesQuery>(Config);

        query.Filters.Statuses.Should().Equal(
            FixtureStatus.Postponed, FixtureStatus.Cancelled, FixtureStatus.Scheduled);
    }

    [Fact]
    public void GetAdminFixturesRequest_WithOnlyEmptyStatuses_ShouldMapToNoStatusFilter()
    {
        var request = new GetAdminFixturesRequest(Statuses: ["", " , "]);

        var query = request.Adapt<GetAdminFixturesQuery>(Config);

        query.Filters.Statuses.Should().BeNull();
    }

    [Fact]
    public void GetAdminVenuesRequest_WithCommaSeparatedGeocodingStatuses_ShouldMapEachStatus()
    {
        var request = new GetAdminVenuesRequest(GeocodingStatuses: ["NotFound, Failed"]);

        var query = request.Adapt<GetAdminVenuesQuery>(Config);

        query.Filters.GeocodingStatuses.Should().Equal(GeocodingStatus.NotFound, GeocodingStatus.Failed);
    }
}
