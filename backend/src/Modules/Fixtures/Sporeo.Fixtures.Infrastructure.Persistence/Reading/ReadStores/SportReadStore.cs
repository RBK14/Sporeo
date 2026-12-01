// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Dapper;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.Fixtures.Application.Sports.Data;
using Sporeo.Fixtures.Application.Sports.Queries.GetActiveSports;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Reading.ReadStores;

internal sealed class SportReadStore(ISqlConnectionFactory sqlConnectionFactory) : ISportReadStore
{
    private sealed record SportStatusDto(string ExternalProviderId, Guid Id);

    public async Task<IReadOnlyDictionary<string, SportId>> GetSportStatusesAsync(
        ExternalProviderKey providerKey,
        IEnumerable<string> sportProviderIds,
        CancellationToken cancellationToken = default)
    {
        var providerIds = sportProviderIds.ToList();
        if (providerIds.Count == 0)
            return new Dictionary<string, SportId>();

        using var connection = sqlConnectionFactory.CreateConnection();

        const string sql = """
            SELECT
                s.external_provider_id,
                s.id
            FROM sports s
            WHERE s.external_provider_key = @ProviderName
              AND s.external_provider_id = ANY(@ProviderIds)
              AND NOT s.is_deleted
            """;

        var result = await connection.QueryAsync<SportStatusDto>(
            new CommandDefinition(
                sql,
                new { ProviderName = providerKey.Value, ProviderIds = providerIds.ToArray() },
                cancellationToken: cancellationToken));

        return result.ToDictionary(
            x => x.ExternalProviderId,
            x => SportId.FromValue(x.Id));
    }

    public async Task<IReadOnlyList<ActiveSportReadModel>> GetActiveSportsAsync(
        CancellationToken cancellationToken = default)
    {
        using var connection = sqlConnectionFactory.CreateConnection();

        const string sql = """
            SELECT
                s.id,
                s.name
            FROM sports s
            WHERE NOT s.is_deleted
              AND EXISTS (
                  SELECT 1
                  FROM leagues l
                  WHERE l.sport_id = s.id
                    AND l.is_monitored
                    AND NOT l.is_deleted)
            ORDER BY s.name ASC
            """;

        var rows = await connection.QueryAsync<ActiveSportRow>(
            new CommandDefinition(sql, cancellationToken: cancellationToken));

        return rows
            .Select(row => new ActiveSportReadModel(SportId.FromValue(row.Id), row.Name))
            .ToList();
    }

    private sealed record ActiveSportRow(Guid Id, string Name);
}
