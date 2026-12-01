// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Dapper;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Leagues.Queries.GetActiveLeagues;
using Sporeo.Fixtures.Application.Leagues.ReadModels;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Reading.ReadStores;

internal sealed class LeagueReadStore(ISqlConnectionFactory sqlConnectionFactory) : ILeagueReadStore
{
    private sealed record LeagueStatusDto(string ExternalProviderId, Guid Id, bool IsMonitored);

    public async Task<IReadOnlyDictionary<string, (LeagueId Id, bool IsMonitored)>> GetLeagueStatusesAsync(
        ExternalProviderKey providerKey,
        IEnumerable<string> leagueProviderIds,
        CancellationToken cancellationToken = default)
    {
        var providerIds = leagueProviderIds.ToList();
        if (providerIds.Count == 0)
            return new Dictionary<string, (LeagueId, bool)>();

        using var connection = sqlConnectionFactory.CreateConnection();

        const string sql = """
            SELECT
                l.external_provider_id,
                l.id,
                l.is_monitored
            FROM leagues l
            WHERE l.external_provider_key = @ProviderName
              AND l.external_provider_id = ANY(@ProviderIds)
              AND NOT l.is_deleted
            """;

        var result = await connection.QueryAsync<LeagueStatusDto>(
            new CommandDefinition(
                sql,
                new { ProviderName = providerKey.Value, ProviderIds = providerIds.ToArray() },
                cancellationToken: cancellationToken));

        return result.ToDictionary(
            x => x.ExternalProviderId,
            x => (LeagueId.FromValue(x.Id), x.IsMonitored));

    }

    public async Task<IReadOnlyList<MonitoredLeagueForSyncReadModel>> GetMonitoredLeaguesForSyncAsync(CancellationToken cancellationToken = default)
    {
        using var connection = sqlConnectionFactory.CreateConnection();

        const string sql = """
        SELECT
            l.id AS league_id
        FROM leagues l
        WHERE l.is_monitored
          AND NOT l.is_deleted
          AND l.external_provider_id IS NOT NULL
        """;

        var result = await connection.QueryAsync<MonitoredLeagueForSyncReadModel>(
            new CommandDefinition(
                sql,
                cancellationToken: cancellationToken));

        return result.ToList();
    }

    public async Task<IReadOnlyList<LeagueWithCurrentSeasonReadModel>> GetMonitoredLeaguesWithCurrentSeasonAsync(CancellationToken cancellationToken = default)
    {
        using var connection = sqlConnectionFactory.CreateConnection();

        const string sql = """
        SELECT
            l.id AS league_id,
            s.name AS current_season_name
        FROM leagues l
        INNER JOIN seasons s ON s.league_id = l.id
          AND s.is_current
          AND NOT s.is_deleted
        WHERE l.is_monitored
          AND NOT l.is_deleted
          AND l.external_provider_id IS NOT NULL
        """;

        var result = await connection.QueryAsync<LeagueWithCurrentSeasonReadModel>(
            new CommandDefinition(
                sql,
                cancellationToken: cancellationToken));

        return result.ToList();
    }

    public async Task<LeagueExternalProviderDataReadModel?> GetLeagueExternalProviderDataAsync(LeagueId leagueId, CancellationToken cancellationToken = default)
    {
        using var connection = sqlConnectionFactory.CreateConnection();

        const string sql = """
        SELECT
            l.external_provider_key AS provider_key,
            l.external_provider_id AS provider_id
        FROM leagues l
        WHERE l.id = @LeagueId
          AND NOT l.is_deleted
        """;

        return await connection.QueryFirstOrDefaultAsync<LeagueExternalProviderDataReadModel>(
            new CommandDefinition(sql, new { LeagueId = leagueId }, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<ActiveLeagueReadModel>> GetActiveLeaguesAsync(
        SportId? sportId = null,
        CancellationToken cancellationToken = default)
    {
        using var connection = sqlConnectionFactory.CreateConnection();

        var parameters = new DynamicParameters();
        var whereClauses = new List<string>
        {
            "l.is_monitored",
            "NOT l.is_deleted"
        };

        if (sportId is not null)
        {
            whereClauses.Add("l.sport_id = @SportId");
            parameters.Add("SportId", sportId);
        }

        var whereSql = string.Join(" AND ", whereClauses);

        var sql = $"""
            SELECT
                l.id,
                l.name,
                l.country,
                s.id AS sport_id,
                s.name AS sport_name,
                sea.id AS current_season_id,
                sea.name AS current_season_name
            FROM leagues l
            INNER JOIN sports s ON l.sport_id = s.id AND NOT s.is_deleted
            LEFT JOIN seasons sea ON sea.league_id = l.id AND sea.is_current AND NOT sea.is_deleted
            WHERE {whereSql}
            ORDER BY s.name ASC, l.name ASC
            """;

        var rows = await connection.QueryAsync<ActiveLeagueRow>(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));

        return rows.Select(MapActiveLeague).ToList();
    }

    private sealed class ActiveLeagueRow
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = null!;
        public string? Country { get; init; }
        public Guid SportId { get; init; }
        public string SportName { get; init; } = null!;
        public Guid? CurrentSeasonId { get; init; }
        public string? CurrentSeasonName { get; init; }
    }

    private static ActiveLeagueReadModel MapActiveLeague(ActiveLeagueRow row) =>
        new(
            LeagueId.FromValue(row.Id),
            row.Name,
            row.Country,
            SportId.FromValue(row.SportId),
            row.SportName,
            row.CurrentSeasonId is null ? null : SeasonId.FromValue(row.CurrentSeasonId.Value),
            row.CurrentSeasonName);
}
