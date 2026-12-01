// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Dapper;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Application.Venues.Queries.GetVenueDetails;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Reading.ReadStores;

internal sealed class VenueReadStore(ISqlConnectionFactory sqlConnectionFactory) : IVenueReadStore
{
    public async Task<VenueDetailsReadModel?> GetVenueDetailsAsync(
        VenueId venueId,
        CancellationToken cancellationToken = default)
    {
        using var connection = sqlConnectionFactory.CreateConnection();

        const string sql = """
            SELECT
                v.id,
                v.name,
                v.street,
                v.city,
                v.country,
                v.latitude::double precision AS latitude,
                v.longitude::double precision AS longitude
            FROM venues v
            WHERE v.id = @VenueId AND NOT v.is_deleted
            """;

        return await connection.QueryFirstOrDefaultAsync<VenueDetailsReadModel>(
            new CommandDefinition(sql, new { VenueId = venueId }, cancellationToken: cancellationToken));
    }
}
