using Dapper;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Application.Common.ReadModels;
using Sporeo.Fixtures.Application.Sports.Data;
using Sporeo.Fixtures.Application.Sports.Queries.GetAdminSportDetails;
using Sporeo.Fixtures.Application.Sports.Queries.GetAdminSports;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Reading.ReadStores;

internal sealed class SportAdminReadStore(ISqlConnectionFactory sqlConnectionFactory) : ISportAdminReadStore
{
    // Columns and league statistics shared by the list and the details. Deleted leagues are not counted, except for a
    // deleted sport: its leagues were deleted with it, and are counted so the numbers match its leagues.
    private const string SportSelectSql = """
        SELECT
            s.Id,
            s.Name,
            s.ExternalProviderName,
            s.ExternalProviderId,
            lc.LeaguesCount,
            lc.MonitoredLeaguesCount,
            s.CreatedOn,
            s.ModifiedOn,
            s.IsDeleted,
            s.DeletedOn
        FROM sports s
        OUTER APPLY (
            SELECT
                COUNT(*) AS LeaguesCount,
                ISNULL(SUM(CASE WHEN l.IsMonitored = 1 THEN 1 ELSE 0 END), 0) AS MonitoredLeaguesCount
            FROM leagues l
            WHERE l.SportId = s.Id AND (l.IsDeleted = 0 OR s.IsDeleted = 1)
        ) lc
        """;

    public async Task<PagedResult<AdminSportListItemReadModel>> GetAdminSportsAsync(
        AdminSportFilters filters,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        using var connection = sqlConnectionFactory.CreateConnection();

        var parameters = new DynamicParameters();
        parameters.Add("Offset", pagination.Offset);
        parameters.Add("PageSize", pagination.PageSize);

        var whereSql = BuildWhereSql(filters, parameters);

        var sql = $"""
            SELECT COUNT(*)
            FROM sports s
            WHERE {whereSql};

            {SportSelectSql}
            WHERE {whereSql}
            ORDER BY s.Name ASC, s.Id ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        using var multi = await connection.QueryMultipleAsync(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));

        var totalCount = await multi.ReadFirstAsync<int>();
        var rows = await multi.ReadAsync<AdminSportRow>();
        return new PagedResult<AdminSportListItemReadModel>(rows.Select(MapListItem), totalCount, pagination);
    }

    public async Task<AdminSportDetailsReadModel?> GetAdminSportDetailsAsync(
        SportId sportId,
        CancellationToken cancellationToken = default)
    {
        using var connection = sqlConnectionFactory.CreateConnection();

        var sql = $"""
            {SportSelectSql}
            WHERE s.Id = @SportId;
            """;

        var row = await connection.QuerySingleOrDefaultAsync<AdminSportRow>(
            new CommandDefinition(sql, new { SportId = sportId.Value }, cancellationToken: cancellationToken));

        return row is null ? null : MapDetails(row);
    }

    private static string BuildWhereSql(AdminSportFilters filters, DynamicParameters parameters)
    {
        var whereClauses = new List<string> { "1 = 1" };

        if (!filters.IncludeDeleted)
            whereClauses.Add("s.IsDeleted = 0");

        if (!string.IsNullOrWhiteSpace(filters.ExternalProviderName))
        {
            whereClauses.Add($"s.ExternalProviderName LIKE @ExternalProviderName {SqlLikePattern.EscapeClause}");
            parameters.Add("ExternalProviderName", SqlLikePattern.Contains(filters.ExternalProviderName.Trim()));
        }

        if (!string.IsNullOrWhiteSpace(filters.SearchTerm))
        {
            whereClauses.Add($"s.Name LIKE @SearchTerm {SqlLikePattern.EscapeClause}");
            parameters.Add("SearchTerm", SqlLikePattern.Contains(filters.SearchTerm.Trim()));
        }

        return string.Join(" AND ", whereClauses);
    }

    private sealed class AdminSportRow
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = null!;
        public string? ExternalProviderName { get; init; }
        public string? ExternalProviderId { get; init; }
        public int LeaguesCount { get; init; }
        public int MonitoredLeaguesCount { get; init; }
        public DateTimeOffset CreatedOn { get; init; }
        public DateTimeOffset? ModifiedOn { get; init; }
        public bool IsDeleted { get; init; }
        public DateTimeOffset? DeletedOn { get; init; }
    }

    private static AdminSportListItemReadModel MapListItem(AdminSportRow row) =>
        new(
            SportId.FromValue(row.Id),
            row.Name,
            ExternalProviderReadModel.From(row.ExternalProviderName, row.ExternalProviderId),
            row.LeaguesCount,
            row.MonitoredLeaguesCount,
            MapAudit(row));

    private static AdminSportDetailsReadModel MapDetails(AdminSportRow row) =>
        new(
            SportId.FromValue(row.Id),
            row.Name,
            ExternalProviderReadModel.From(row.ExternalProviderName, row.ExternalProviderId),
            row.LeaguesCount,
            row.MonitoredLeaguesCount,
            MapAudit(row));

    private static AuditInfoReadModel MapAudit(AdminSportRow row) =>
        new(row.CreatedOn, row.ModifiedOn, row.IsDeleted, row.DeletedOn);
}
