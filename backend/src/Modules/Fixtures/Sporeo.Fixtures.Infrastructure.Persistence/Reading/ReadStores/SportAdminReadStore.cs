// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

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
            s.id,
            s.name,
            s.external_provider_key AS external_provider_name,
            s.external_provider_id,
            lc.leagues_count,
            lc.monitored_leagues_count,
            s.created_on,
            s.modified_on,
            s.is_deleted,
            s.deleted_on
        FROM sports s
        LEFT JOIN LATERAL (
            SELECT
                COUNT(*)::int AS leagues_count,
                COALESCE(SUM(CASE WHEN l.is_monitored THEN 1 ELSE 0 END), 0)::int AS monitored_leagues_count
            FROM leagues l
            WHERE l.sport_id = s.id AND (NOT l.is_deleted OR s.is_deleted)
        ) lc ON true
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
            SELECT COUNT(*)::int
            FROM sports s
            WHERE {whereSql};

            {SportSelectSql}
            WHERE {whereSql}
            ORDER BY s.name ASC, s.id ASC
            LIMIT @PageSize OFFSET @Offset;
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
            WHERE s.id = @SportId;
            """;

        var row = await connection.QuerySingleOrDefaultAsync<AdminSportRow>(
            new CommandDefinition(sql, new { SportId = sportId.Value }, cancellationToken: cancellationToken));

        return row is null ? null : MapDetails(row);
    }

    private static string BuildWhereSql(AdminSportFilters filters, DynamicParameters parameters)
    {
        var whereClauses = new List<string> { "1 = 1" };

        if (!filters.IncludeDeleted)
            whereClauses.Add("NOT s.is_deleted");

        if (filters.ProviderKey is not null)
        {
            whereClauses.Add("s.external_provider_key = @ProviderKey");
            parameters.Add("ProviderKey", filters.ProviderKey);
        }

        if (!string.IsNullOrWhiteSpace(filters.SearchTerm))
        {
            whereClauses.Add($"s.name ILIKE @SearchTerm {SqlLikePattern.EscapeClause}");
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
