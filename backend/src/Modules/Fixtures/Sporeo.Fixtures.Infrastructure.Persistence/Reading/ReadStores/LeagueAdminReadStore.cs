// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Dapper;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Application.Common.ReadModels;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagueDetails;
using Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagues;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Reading.ReadStores;

internal sealed class LeagueAdminReadStore(ISqlConnectionFactory sqlConnectionFactory) : ILeagueAdminReadStore
{
    public async Task<PagedResult<AdminLeagueListItemReadModel>> GetAdminLeaguesAsync(
        AdminLeagueFilters filters,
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
            FROM leagues l
            WHERE {whereSql};

            SELECT
                l.id,
                l.name,
                l.country,
                s.id AS sport_id,
                s.name AS sport_name,
                l.external_provider_key AS external_provider_name,
                l.external_provider_id,
                l.is_monitored,
                l.is_manually_edited,
                cur.name AS current_season_name,
                (SELECT COUNT(*)::int FROM seasons sc WHERE sc.league_id = l.id AND NOT sc.is_deleted) AS seasons_count,
                l.created_on,
                l.modified_on,
                l.is_deleted,
                l.deleted_on
            FROM leagues l
            INNER JOIN sports s ON l.sport_id = s.id
            LEFT JOIN LATERAL (
                SELECT sea.name
                FROM seasons sea
                WHERE sea.league_id = l.id AND sea.is_current AND NOT sea.is_deleted
                ORDER BY sea.created_on DESC
                LIMIT 1
            ) cur ON true
            WHERE {whereSql}
            ORDER BY s.name ASC, l.name ASC, l.id ASC
            LIMIT @PageSize OFFSET @Offset;
            """;

        using var multi = await connection.QueryMultipleAsync(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));

        var totalCount = await multi.ReadFirstAsync<int>();
        var rows = await multi.ReadAsync<AdminLeagueListItemRow>();
        return new PagedResult<AdminLeagueListItemReadModel>(rows.Select(MapListItem), totalCount, pagination);
    }

    public async Task<AdminLeagueDetailsReadModel?> GetAdminLeagueDetailsAsync(
        LeagueId leagueId,
        CancellationToken cancellationToken = default)
    {
        using var connection = sqlConnectionFactory.CreateConnection();

        const string sql = """
            SELECT
                l.id,
                l.name,
                l.country,
                s.id AS sport_id,
                s.name AS sport_name,
                s.is_deleted AS sport_is_deleted,
                l.external_provider_key AS external_provider_name,
                l.external_provider_id,
                l.is_monitored,
                l.is_manually_edited,
                l.created_on,
                l.modified_on,
                l.is_deleted,
                l.deleted_on
            FROM leagues l
            INNER JOIN sports s ON l.sport_id = s.id
            WHERE l.id = @LeagueId;

            SELECT
                sea.id,
                sea.name,
                sea.is_current,
                (SELECT COUNT(*)::int FROM fixtures f WHERE f.season_id = sea.id AND NOT f.is_deleted) AS fixtures_count,
                sea.created_on,
                sea.modified_on,
                sea.is_deleted,
                sea.deleted_on
            FROM seasons sea
            WHERE sea.league_id = @LeagueId
            ORDER BY sea.is_current DESC, sea.created_on DESC, sea.id ASC;
            """;

        using var multi = await connection.QueryMultipleAsync(
            new CommandDefinition(sql, new { LeagueId = leagueId }, cancellationToken: cancellationToken));

        var league = await multi.ReadSingleOrDefaultAsync<AdminLeagueDetailsRow>();
        if (league is null)
            return null;

        var seasons = await multi.ReadAsync<AdminLeagueSeasonRow>();
        return MapDetails(league, seasons);
    }

    private static string BuildWhereSql(AdminLeagueFilters filters, DynamicParameters parameters)
    {
        var whereClauses = new List<string> { "1 = 1" };

        if (!filters.IncludeDeleted)
            whereClauses.Add("NOT l.is_deleted");

        if (filters.SportId is not null)
        {
            whereClauses.Add("l.sport_id = @SportId");
            parameters.Add("SportId", filters.SportId);
        }

        if (filters.IsMonitored is not null)
        {
            whereClauses.Add("l.is_monitored = @IsMonitored");
            parameters.Add("IsMonitored", filters.IsMonitored.Value);
        }

        if (filters.IsManuallyEdited is not null)
        {
            whereClauses.Add("l.is_manually_edited = @IsManuallyEdited");
            parameters.Add("IsManuallyEdited", filters.IsManuallyEdited.Value);
        }

        if (filters.ProviderKey is not null)
        {
            whereClauses.Add("l.external_provider_key = @ProviderKey");
            parameters.Add("ProviderKey", filters.ProviderKey);
        }

        if (!string.IsNullOrWhiteSpace(filters.SearchTerm))
        {
            whereClauses.Add($"l.name ILIKE @SearchTerm {SqlLikePattern.EscapeClause}");
            parameters.Add("SearchTerm", SqlLikePattern.Contains(filters.SearchTerm.Trim()));
        }

        return string.Join(" AND ", whereClauses);
    }

    private sealed class AdminLeagueListItemRow
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = null!;
        public string? Country { get; init; }
        public Guid SportId { get; init; }
        public string SportName { get; init; } = null!;
        public string? ExternalProviderName { get; init; }
        public string? ExternalProviderId { get; init; }
        public bool IsMonitored { get; init; }
        public bool IsManuallyEdited { get; init; }
        public string? CurrentSeasonName { get; init; }
        public int SeasonsCount { get; init; }
        public DateTimeOffset CreatedOn { get; init; }
        public DateTimeOffset? ModifiedOn { get; init; }
        public bool IsDeleted { get; init; }
        public DateTimeOffset? DeletedOn { get; init; }
    }

    private sealed class AdminLeagueDetailsRow
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = null!;
        public string? Country { get; init; }
        public Guid SportId { get; init; }
        public string SportName { get; init; } = null!;
        public bool SportIsDeleted { get; init; }
        public string? ExternalProviderName { get; init; }
        public string? ExternalProviderId { get; init; }
        public bool IsMonitored { get; init; }
        public bool IsManuallyEdited { get; init; }
        public DateTimeOffset CreatedOn { get; init; }
        public DateTimeOffset? ModifiedOn { get; init; }
        public bool IsDeleted { get; init; }
        public DateTimeOffset? DeletedOn { get; init; }
    }

    private sealed class AdminLeagueSeasonRow
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = null!;
        public bool IsCurrent { get; init; }
        public int FixturesCount { get; init; }
        public DateTimeOffset CreatedOn { get; init; }
        public DateTimeOffset? ModifiedOn { get; init; }
        public bool IsDeleted { get; init; }
        public DateTimeOffset? DeletedOn { get; init; }
    }

    private static AdminLeagueListItemReadModel MapListItem(AdminLeagueListItemRow row) =>
        new(
            LeagueId.FromValue(row.Id),
            row.Name,
            row.Country,
            SportId.FromValue(row.SportId),
            row.SportName,
            ExternalProviderReadModel.From(row.ExternalProviderName, row.ExternalProviderId),
            row.IsMonitored,
            row.IsManuallyEdited,
            SyncStateResolver.Resolve(row.ExternalProviderName, row.IsManuallyEdited),
            row.CurrentSeasonName,
            row.SeasonsCount,
            new AuditInfoReadModel(row.CreatedOn, row.ModifiedOn, row.IsDeleted, row.DeletedOn));

    private static AdminLeagueDetailsReadModel MapDetails(
        AdminLeagueDetailsRow row,
        IEnumerable<AdminLeagueSeasonRow> seasons) =>
        new(
            LeagueId.FromValue(row.Id),
            row.Name,
            row.Country,
            new AdminLeagueSportReadModel(SportId.FromValue(row.SportId), row.SportName, row.SportIsDeleted),
            ExternalProviderReadModel.From(row.ExternalProviderName, row.ExternalProviderId),
            row.IsMonitored,
            row.IsManuallyEdited,
            SyncStateResolver.Resolve(row.ExternalProviderName, row.IsManuallyEdited),
            new AuditInfoReadModel(row.CreatedOn, row.ModifiedOn, row.IsDeleted, row.DeletedOn),
            seasons
                .Select(season => new AdminLeagueSeasonReadModel(
                    SeasonId.FromValue(season.Id),
                    season.Name,
                    season.IsCurrent,
                    season.FixturesCount,
                    new AuditInfoReadModel(season.CreatedOn, season.ModifiedOn, season.IsDeleted, season.DeletedOn)))
                .ToList());
}
