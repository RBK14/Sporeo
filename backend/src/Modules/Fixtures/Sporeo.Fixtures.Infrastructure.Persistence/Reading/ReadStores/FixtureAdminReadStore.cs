using Dapper;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Application.Common.ReadModels;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Application.Fixtures.Queries.Common;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetAdminFixtureDetails;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetAdminFixtures;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.Enums;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Reading.ReadStores;

internal sealed class FixtureAdminReadStore(ISqlConnectionFactory sqlConnectionFactory) : IFixtureAdminReadStore
{
    public async Task<PagedResult<AdminFixtureListItemReadModel>> GetAdminFixturesAsync(
        AdminFixtureFilters filters,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        using var connection = sqlConnectionFactory.CreateConnection();

        var parameters = new DynamicParameters();
        parameters.Add("Offset", pagination.Offset);
        parameters.Add("PageSize", pagination.PageSize);

        var whereSql = BuildWhereSql(filters, parameters);

        // Related rows are joined regardless of soft-delete so administrators can see orphaned references.
        var sql = $"""
            SELECT COUNT(*)::int
            FROM fixtures f
            WHERE {whereSql};

            SELECT
                f.id,
                f.name,
                f.start_date,
                f.status,
                s.name AS sport_name,
                l.name AS league_name,
                sea.name AS season_name,
                v.name AS venue_name,
                f.external_provider_key AS external_provider_name,
                f.external_provider_id,
                f.is_manually_edited,
                f.created_on,
                f.modified_on,
                f.is_deleted,
                f.deleted_on
            FROM fixtures f
            INNER JOIN sports s ON f.sport_id = s.id
            LEFT JOIN leagues l ON f.league_id = l.id
            LEFT JOIN seasons sea ON f.season_id = sea.id
            LEFT JOIN venues v ON f.venue_id = v.id
            WHERE {whereSql}
            ORDER BY f.start_date DESC, f.id ASC
            LIMIT @PageSize OFFSET @Offset;
            """;

        using var multi = await connection.QueryMultipleAsync(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));

        var totalCount = await multi.ReadFirstAsync<int>();
        var rows = await multi.ReadAsync<AdminFixtureListItemRow>();
        return new PagedResult<AdminFixtureListItemReadModel>(rows.Select(MapListItem), totalCount, pagination);
    }

    public async Task<AdminFixtureDetailsReadModel?> GetAdminFixtureDetailsAsync(
        FixtureId fixtureId,
        CancellationToken cancellationToken = default)
    {
        using var connection = sqlConnectionFactory.CreateConnection();

        const string sql = """
            SELECT
                f.id,
                f.name,
                f.start_date,
                f.status,
                f.external_provider_key AS external_provider_name,
                f.external_provider_id,
                f.is_manually_edited,
                f.created_on,
                f.modified_on,
                f.is_deleted,
                f.deleted_on,
                spo.id AS sport_id,
                spo.name AS sport_name,
                spo.is_deleted AS sport_is_deleted,
                l.id AS league_id,
                l.name AS league_name,
                l.is_monitored AS league_is_monitored,
                l.is_deleted AS league_is_deleted,
                sea.id AS season_id,
                sea.name AS season_name,
                sea.is_current AS season_is_current,
                sea.is_deleted AS season_is_deleted,
                v.id AS venue_id,
                v.name AS venue_name,
                v.street AS venue_street,
                v.city AS venue_city,
                v.country AS venue_country,
                v.latitude::double precision AS venue_latitude,
                v.longitude::double precision AS venue_longitude,
                v.geocoding_status AS venue_geocoding_status,
                v.is_deleted AS venue_is_deleted
            FROM fixtures f
            INNER JOIN sports spo ON f.sport_id = spo.id
            LEFT JOIN leagues l ON f.league_id = l.id
            LEFT JOIN seasons sea ON f.season_id = sea.id
            LEFT JOIN venues v ON f.venue_id = v.id
            WHERE f.id = @FixtureId
            """;

        var row = await connection.QuerySingleOrDefaultAsync<AdminFixtureDetailsRow>(
            new CommandDefinition(sql, new { FixtureId = fixtureId }, cancellationToken: cancellationToken));

        return row is null ? null : MapDetails(row);
    }

    private static string BuildWhereSql(AdminFixtureFilters filters, DynamicParameters parameters)
    {
        var whereClauses = new List<string> { "1 = 1" };

        if (!filters.IncludeDeleted)
            whereClauses.Add("NOT f.is_deleted");

        if (filters.SportId is not null)
        {
            whereClauses.Add("f.sport_id = @SportId");
            parameters.Add("SportId", filters.SportId);
        }

        if (filters.LeagueId is not null)
        {
            whereClauses.Add("f.league_id = @LeagueId");
            parameters.Add("LeagueId", filters.LeagueId);
        }

        if (filters.SeasonId is not null)
        {
            whereClauses.Add("f.season_id = @SeasonId");
            parameters.Add("SeasonId", filters.SeasonId);
        }

        if (filters.VenueId is not null)
        {
            whereClauses.Add("f.venue_id = @VenueId");
            parameters.Add("VenueId", filters.VenueId);
        }

        if (filters.DateFrom.HasValue)
        {
            whereClauses.Add("f.start_date >= @DateFrom");
            parameters.Add("DateFrom", filters.DateFrom.Value);
        }

        if (filters.DateTo.HasValue)
        {
            whereClauses.Add("f.start_date <= @DateTo");
            parameters.Add("DateTo", filters.DateTo.Value);
        }

        if (filters.Statuses is { Count: > 0 })
        {
            whereClauses.Add("f.status = ANY(@Statuses)");
            parameters.Add("Statuses", filters.Statuses.Select(status => status.ToString()).ToArray());
        }

        if (filters.ProviderKey is not null)
        {
            whereClauses.Add("f.external_provider_key = @ProviderKey");
            parameters.Add("ProviderKey", filters.ProviderKey);
        }

        if (filters.ProviderId is not null)
        {
            whereClauses.Add("f.external_provider_id = @ProviderId");
            parameters.Add("ProviderId", filters.ProviderId);
        }

        if (filters.SyncStates is { Count: > 0 })
        {
            whereClauses.Add($"({string.Join(" OR ", filters.SyncStates.Distinct().Select(SyncStateSql))})");
        }

        if (filters.IsManuallyEdited is not null)
        {
            whereClauses.Add("f.is_manually_edited = @IsManuallyEdited");
            parameters.Add("IsManuallyEdited", filters.IsManuallyEdited.Value);
        }

        if (!string.IsNullOrWhiteSpace(filters.SearchTerm))
        {
            whereClauses.Add($"f.name ILIKE @SearchTerm {SqlLikePattern.EscapeClause}");
            parameters.Add("SearchTerm", SqlLikePattern.Contains(filters.SearchTerm.Trim()));
        }

        return string.Join(" AND ", whereClauses);
    }

    // Mirrors SyncStateResolver: a fixture without a provider is local, otherwise the manual-edit flag decides.
    private static string SyncStateSql(SyncState syncState) => syncState switch
    {
        SyncState.LocalOnly => "f.external_provider_key IS NULL",
        SyncState.ManuallyLocked => "(f.external_provider_key IS NOT NULL AND f.is_manually_edited)",
        SyncState.Synced => "(f.external_provider_key IS NOT NULL AND NOT f.is_manually_edited)",
        _ => throw new ArgumentOutOfRangeException(nameof(syncState), syncState, "Unknown synchronization state."),
    };

    private sealed class AdminFixtureListItemRow
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = null!;
        public DateTimeOffset StartDate { get; init; }
        public FixtureStatus Status { get; init; }
        public string SportName { get; init; } = null!;
        public string? LeagueName { get; init; }
        public string? SeasonName { get; init; }
        public string? VenueName { get; init; }
        public string? ExternalProviderName { get; init; }
        public string? ExternalProviderId { get; init; }
        public bool IsManuallyEdited { get; init; }
        public DateTimeOffset CreatedOn { get; init; }
        public DateTimeOffset? ModifiedOn { get; init; }
        public bool IsDeleted { get; init; }
        public DateTimeOffset? DeletedOn { get; init; }
    }

    private sealed class AdminFixtureDetailsRow
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = null!;
        public DateTimeOffset StartDate { get; init; }
        public FixtureStatus Status { get; init; }
        public string? ExternalProviderName { get; init; }
        public string? ExternalProviderId { get; init; }
        public bool IsManuallyEdited { get; init; }
        public DateTimeOffset CreatedOn { get; init; }
        public DateTimeOffset? ModifiedOn { get; init; }
        public bool IsDeleted { get; init; }
        public DateTimeOffset? DeletedOn { get; init; }
        public Guid SportId { get; init; }
        public string SportName { get; init; } = null!;
        public bool SportIsDeleted { get; init; }
        public Guid? LeagueId { get; init; }
        public string? LeagueName { get; init; }
        public bool? LeagueIsMonitored { get; init; }
        public bool? LeagueIsDeleted { get; init; }
        public Guid? SeasonId { get; init; }
        public string? SeasonName { get; init; }
        public bool? SeasonIsCurrent { get; init; }
        public bool? SeasonIsDeleted { get; init; }
        public Guid? VenueId { get; init; }
        public string? VenueName { get; init; }
        public string? VenueStreet { get; init; }
        public string? VenueCity { get; init; }
        public string? VenueCountry { get; init; }
        public double? VenueLatitude { get; init; }
        public double? VenueLongitude { get; init; }
        public GeocodingStatus? VenueGeocodingStatus { get; init; }
        public bool? VenueIsDeleted { get; init; }
    }

    private static AdminFixtureListItemReadModel MapListItem(AdminFixtureListItemRow row) =>
        new(
            FixtureId.FromValue(row.Id),
            row.Name,
            row.StartDate,
            row.Status,
            row.SportName,
            row.LeagueName,
            row.SeasonName,
            row.VenueName,
            ExternalProviderReadModel.From(row.ExternalProviderName, row.ExternalProviderId),
            row.IsManuallyEdited,
            SyncStateResolver.Resolve(row.ExternalProviderName, row.IsManuallyEdited),
            new AuditInfoReadModel(row.CreatedOn, row.ModifiedOn, row.IsDeleted, row.DeletedOn));

    private static AdminFixtureDetailsReadModel MapDetails(AdminFixtureDetailsRow row)
    {
        AdminFixtureLeagueReadModel? league = row.LeagueId is null
            ? null
            : new AdminFixtureLeagueReadModel(
                LeagueId.FromValue(row.LeagueId.Value),
                row.LeagueName!,
                row.LeagueIsMonitored!.Value,
                row.LeagueIsDeleted!.Value);

        AdminFixtureSeasonReadModel? season = row.SeasonId is null
            ? null
            : new AdminFixtureSeasonReadModel(
                SeasonId.FromValue(row.SeasonId.Value),
                row.SeasonName!,
                row.SeasonIsCurrent!.Value,
                row.SeasonIsDeleted!.Value);

        AdminFixtureVenueReadModel? venue = row.VenueId is null
            ? null
            : new AdminFixtureVenueReadModel(
                VenueId.FromValue(row.VenueId.Value),
                row.VenueName!,
                row.VenueStreet,
                row.VenueCity,
                row.VenueCountry,
                row.VenueLatitude,
                row.VenueLongitude,
                row.VenueGeocodingStatus!.Value,
                row.VenueIsDeleted!.Value);

        return new AdminFixtureDetailsReadModel(
            FixtureId.FromValue(row.Id),
            row.Name,
            row.StartDate,
            row.Status,
            new AdminFixtureSyncReadModel(
                ExternalProviderReadModel.From(row.ExternalProviderName, row.ExternalProviderId),
                row.IsManuallyEdited,
                SyncStateResolver.Resolve(row.ExternalProviderName, row.IsManuallyEdited)),
            new AuditInfoReadModel(row.CreatedOn, row.ModifiedOn, row.IsDeleted, row.DeletedOn),
            new AdminFixtureSportReadModel(SportId.FromValue(row.SportId), row.SportName, row.SportIsDeleted),
            league,
            season,
            venue);
    }
}
