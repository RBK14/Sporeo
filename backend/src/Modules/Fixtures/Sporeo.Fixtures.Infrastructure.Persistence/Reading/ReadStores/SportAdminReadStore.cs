using Dapper;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Application.Common.ReadModels;
using Sporeo.Fixtures.Application.Sports.Data;
using Sporeo.Fixtures.Application.Sports.Queries.GetAdminSports;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Reading.ReadStores;

internal sealed class SportAdminReadStore(ISqlConnectionFactory sqlConnectionFactory) : ISportAdminReadStore
{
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
                WHERE l.SportId = s.Id AND l.IsDeleted = 0
            ) lc
            WHERE {whereSql}
            ORDER BY s.Name ASC, s.Id ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
            """;

        using var multi = await connection.QueryMultipleAsync(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));

        var totalCount = await multi.ReadFirstAsync<int>();
        var rows = await multi.ReadAsync<AdminSportListItemRow>();
        return new PagedResult<AdminSportListItemReadModel>(rows.Select(MapListItem), totalCount, pagination);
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

    private sealed class AdminSportListItemRow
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

    private static AdminSportListItemReadModel MapListItem(AdminSportListItemRow row) =>
        new(
            SportId.FromValue(row.Id),
            row.Name,
            ExternalProviderReadModel.From(row.ExternalProviderName, row.ExternalProviderId),
            row.LeaguesCount,
            row.MonitoredLeaguesCount,
            new AuditInfoReadModel(row.CreatedOn, row.ModifiedOn, row.IsDeleted, row.DeletedOn));
}
