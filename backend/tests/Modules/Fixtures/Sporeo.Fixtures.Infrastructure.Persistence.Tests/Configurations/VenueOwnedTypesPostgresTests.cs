// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.Time.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Sporeo.BuildingBlocks.Domain.Time;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Fixtures.Infrastructure.Persistence;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

[Collection(FixturesPostgresCollection.Name)]
public sealed class VenueOwnedTypesPostgresTests
{
    [Fact]
    public async Task SaveChanges_ShouldPersistAddressCoordinatesAndLocation()
    {
        const string databaseName = "sporeo_fixtures_owned_types_tests";
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync(databaseName);

        Guid venueId;
        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var coords = Coordinates.Create(52.2297, 21.0122).Value;
            var address = Address.Create("ul. Test 1", "Warsaw", "Poland").Value;
            var venue = Venue.CreateManually("Diag Venue", address, coords).Value;
            venueId = venue.Id.Value;
            db.Venues.Add(venue);
            await db.SaveChangesAsync();
        }

        await AssertVenuePersistedAsync(databaseName, venueId, expectLocation: true);
    }

    [Fact]
    public async Task SaveChanges_WithAddRangeGraph_ShouldPersistOwnedVenueTypes()
    {
        const string databaseName = "sporeo_fixtures_owned_types_graph_tests";
        var original = SystemTimeProvider.Provider;
        SystemTimeProvider.Provider = new FakeTimeProvider(new DateTimeOffset(2026, 9, 1, 12, 0, 0, TimeSpan.Zero));

        try
        {
            await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync(databaseName);
            Guid venueId;

            await using (var scope = provider.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
                var sport = Sport.Create("Football").Value;
                var coords = Coordinates.Create(52.2297, 21.0122).Value;
                var address = Address.Create("ul. Test 1", "Warsaw", "Poland").Value;
                var venue = Venue.CreateManually("Diag Venue", address, coords).Value;
                var fixture = Fixture.CreateManually(
                    sport.Id,
                    null,
                    null,
                    "Match",
                    new DateTimeOffset(2026, 10, 1, 18, 0, 0, TimeSpan.Zero), venueId: venue.Id).Value;

                venueId = venue.Id.Value;
                db.AddRange(sport, venue, fixture);
                await db.SaveChangesAsync();
            }

            await AssertVenuePersistedAsync(databaseName, venueId, expectLocation: true);
        }
        finally
        {
            SystemTimeProvider.Provider = original;
        }
    }

    private static async Task AssertVenuePersistedAsync(string databaseName, Guid venueId, bool expectLocation)
    {
        await using var connection = new NpgsqlConnection(FixturesPostgresTestDatabase.CreateConnectionString(databaseName));
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT street, city, country, latitude, longitude,
                   CASE WHEN location IS NULL THEN 1 ELSE 0 END AS location_is_null
            FROM venues
            WHERE id = @id
            """;
        command.Parameters.AddWithValue("id", venueId);

        await using var reader = await command.ExecuteReaderAsync();
        reader.Read().Should().BeTrue();
        reader.GetString(0).Should().Be("ul. Test 1");
        reader.GetString(1).Should().Be("Warsaw");
        reader.GetString(2).Should().Be("Poland");
        reader.GetDecimal(3).Should().Be(52.2297m);
        reader.GetDecimal(4).Should().Be(21.0122m);
        reader.GetInt32(5).Should().Be(expectLocation ? 0 : 1);
    }
}
