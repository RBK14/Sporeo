// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Infrastructure.Persistence;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;
using DomainCoordinates = Sporeo.Fixtures.Domain.Venues.ValueObjects.Coordinates;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

[Collection(FixturesPostgresCollection.Name)]
public sealed class SpatialIndexPostgresTests
{
    private const string DatabaseName = "sporeo_fixtures_spatial_tests";

    [Fact]
    public async Task Migration_CreatesGistSpatialIndex_AndSupportsNearbyQuery()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync(DatabaseName);

        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();

        var coordinates = DomainCoordinates.Create(52.2297, 21.0122).Value;
        db.Venues.Add(Venue.CreateManually("National Stadium", coordinates: coordinates).Value);
        await db.SaveChangesAsync();

        await using var verifyConnection = new NpgsqlConnection(FixturesPostgresTestDatabase.CreateConnectionString(DatabaseName));
        await verifyConnection.OpenAsync();

        await using var nearbyCommand = new NpgsqlCommand("""
            SELECT count(*) FROM venues
            WHERE ST_DWithin(location, ST_SetSRID(ST_MakePoint(21.0122, 52.2297), 4326)::geography, 1000);
            """, verifyConnection);
        ((long)(await nearbyCommand.ExecuteScalarAsync())!).Should().Be(1);

        await using var indexCommand = new NpgsqlCommand("""
            SELECT indexname, indexdef
            FROM pg_indexes
            WHERE tablename = 'venues' AND indexname = 'ix_venues_location';
            """, verifyConnection);
        await using (var reader = await indexCommand.ExecuteReaderAsync())
        {
            (await reader.ReadAsync()).Should().BeTrue();
            reader.GetString(0).Should().Be("ix_venues_location");
            reader.GetString(1).Should().Contain("USING gist").And.Contain("location");
        }

        // With a single row the planner prefers a sequential scan, so it is switched off to prove the index can serve
        // a nearby query: ST_DWithin on a geography column is index-assisted through the GiST operator class.
        await using var planCommand = new NpgsqlCommand("""
            SET enable_seqscan = off;
            EXPLAIN (FORMAT TEXT)
            SELECT count(*) FROM venues
            WHERE ST_DWithin(location, ST_SetSRID(ST_MakePoint(21.0122, 52.2297), 4326)::geography, 1000);
            """, verifyConnection);
        var plan = new List<string>();
        await using (var reader = await planCommand.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
                plan.Add(reader.GetString(0));
        }

        string.Join('\n', plan).Should().Contain("ix_venues_location");
    }
}
