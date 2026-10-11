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
            SELECT COUNT(*)
            FROM fixtures f
            WHERE {whereSql};

            SELECT
                f.Id,
                f.Name,
                f.StartDate,
                f.Status,
                s.Name AS SportName,
                l.Name AS LeagueName,
                sea.Name AS SeasonName,
                v.Name AS VenueName,
                f.ExternalProviderName,
                f.ExternalProviderId,
                f.IsManuallyEdited,
                f.CreatedOn,
                f.ModifiedOn,
                f.IsDeleted,
                f.DeletedOn
            FROM fixtures f
            INNER JOIN sports s ON f.SportId = s.Id
            LEFT JOIN leagues l ON f.LeagueId = l.Id
            LEFT JOIN seasons sea ON f.SeasonId = sea.Id
            LEFT JOIN venues v ON f.VenueId = v.Id
            WHERE {whereSql}
            ORDER BY f.StartDate DESC, f.Id ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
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
                f.Id,
                f.Name,
                f.StartDate,
                f.Status,
                f.ExternalProviderName,
                f.ExternalProviderId,
                f.IsManuallyEdited,
                f.CreatedOn,
                f.ModifiedOn,
                f.IsDeleted,
                f.DeletedOn,
                spo.Id AS SportId,
                spo.Name AS SportName,
                spo.IsDeleted AS SportIsDeleted,
                l.Id AS LeagueId,
                l.Name AS LeagueName,
                l.IsMonitored AS LeagueIsMonitored,
                l.IsDeleted AS LeagueIsDeleted,
                sea.Id AS SeasonId,
                sea.Name AS SeasonName,
                sea.IsCurrent AS SeasonIsCurrent,
                sea.IsDeleted AS SeasonIsDeleted,
                v.Id AS VenueId,
                v.Name AS VenueName,
                v.Street AS VenueStreet,
                v.City AS VenueCity,
                v.Country AS VenueCountry,
                CAST(v.Latitude AS float) AS VenueLatitude,
                CAST(v.Longitude AS float) AS VenueLongitude,
                v.GeocodingStatus AS VenueGeocodingStatus,
                v.IsDeleted AS VenueIsDeleted
            FROM fixtures f
            INNER JOIN sports spo ON f.SportId = spo.Id
            LEFT JOIN leagues l ON f.LeagueId = l.Id
            LEFT JOIN seasons sea ON f.SeasonId = sea.Id
            LEFT JOIN venues v ON f.VenueId = v.Id
            WHERE f.Id = @FixtureId
            """;

        var row = await connection.QuerySingleOrDefaultAsync<AdminFixtureDetailsRow>(
            new CommandDefinition(sql, new { FixtureId = fixtureId }, cancellationToken: cancellationToken));

        return row is null ? null : MapDetails(row);
    }

    private static string BuildWhereSql(AdminFixtureFilters filters, DynamicParameters parameters)
    {
        var whereClauses = new List<string> { "1 = 1" };

        if (!filters.IncludeDeleted)
            whereClauses.Add("f.IsDeleted = 0");

        if (filters.SportId is not null)
        {
            whereClauses.Add("f.SportId = @SportId");
            parameters.Add("SportId", filters.SportId);
        }

        if (filters.LeagueId is not null)
        {
            whereClauses.Add("f.LeagueId = @LeagueId");
            parameters.Add("LeagueId", filters.LeagueId);
        }

        if (filters.SeasonId is not null)
        {
            whereClauses.Add("f.SeasonId = @SeasonId");
            parameters.Add("SeasonId", filters.SeasonId);
        }

        if (filters.VenueId is not null)
        {
            whereClauses.Add("f.VenueId = @VenueId");
            parameters.Add("VenueId", filters.VenueId);
        }

        if (filters.DateFrom.HasValue)
        {
            whereClauses.Add("f.StartDate >= @DateFrom");
            parameters.Add("DateFrom", filters.DateFrom.Value);
        }

        if (filters.DateTo.HasValue)
        {
            whereClauses.Add("f.StartDate <= @DateTo");
            parameters.Add("DateTo", filters.DateTo.Value);
        }

        if (filters.Statuses is { Count: > 0 })
        {
            whereClauses.Add("f.Status IN @Statuses");
            parameters.Add("Statuses", filters.Statuses.Select(status => status.ToString()).ToArray());
        }

        if (filters.ExternalProviderName is not null && filters.ExternalProviderId is not null)
        {
            // Provider name and identifier together identify a single fixture, so the name must match exactly.
            whereClauses.Add("f.ExternalProviderName = @ExternalProviderName");
            parameters.Add("ExternalProviderName", filters.ExternalProviderName);
        }
        else if (!string.IsNullOrWhiteSpace(filters.ExternalProviderName))
        {
            whereClauses.Add($"f.ExternalProviderName LIKE @ExternalProviderName {SqlLikePattern.EscapeClause}");
            parameters.Add("ExternalProviderName", SqlLikePattern.Contains(filters.ExternalProviderName.Trim()));
        }

        if (filters.ExternalProviderId is not null)
        {
            whereClauses.Add("f.ExternalProviderId = @ExternalProviderId");
            parameters.Add("ExternalProviderId", filters.ExternalProviderId);
        }

        if (filters.SyncStates is { Count: > 0 })
        {
            whereClauses.Add($"({string.Join(" OR ", filters.SyncStates.Distinct().Select(SyncStateSql))})");
        }

        if (filters.IsManuallyEdited is not null)
        {
            whereClauses.Add("f.IsManuallyEdited = @IsManuallyEdited");
            parameters.Add("IsManuallyEdited", filters.IsManuallyEdited.Value);
        }

        if (!string.IsNullOrWhiteSpace(filters.SearchTerm))
        {
            whereClauses.Add($"f.Name LIKE @SearchTerm {SqlLikePattern.EscapeClause}");
            parameters.Add("SearchTerm", SqlLikePattern.Contains(filters.SearchTerm.Trim()));
        }

        return string.Join(" AND ", whereClauses);
    }

    // Mirrors SyncStateResolver: a fixture without a provider is local, otherwise the manual-edit flag decides.
    private static string SyncStateSql(SyncState syncState) => syncState switch
    {
        SyncState.LocalOnly => "f.ExternalProviderName IS NULL",
        SyncState.ManuallyLocked => "(f.ExternalProviderName IS NOT NULL AND f.IsManuallyEdited = 1)",
        SyncState.Synced => "(f.ExternalProviderName IS NOT NULL AND f.IsManuallyEdited = 0)",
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
