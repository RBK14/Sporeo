// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NetTopologySuite.Geometries;
using Npgsql;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;
using DomainCoordinates = Sporeo.Fixtures.Domain.Venues.ValueObjects.Coordinates;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

[Collection(FixturesPostgresCollection.Name)]
public sealed class VenueLocationGeneratedColumnPostgresTests
{
    private const string DatabaseName = "sporeo_fixtures_venue_location_tests";

    [Fact]
    public async Task Migration_CreatesLocationAsStoredGeneratedColumn()
    {
        var databaseName = $"{DatabaseName}_column";
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync(databaseName);

        await using var connection = new NpgsqlConnection(FixturesPostgresTestDatabase.CreateConnectionString(databaseName));
        await connection.OpenAsync();

        // attgenerated: 's' = STORED, 'v' = VIRTUAL; only a stored column can carry the GiST index.
        await using var command = new NpgsqlCommand("""
            SELECT a.attgenerated::text, pg_get_expr(d.adbin, d.adrelid)
            FROM pg_attribute a
            JOIN pg_attrdef d ON d.adrelid = a.attrelid AND d.adnum = a.attnum
            WHERE a.attrelid = 'venues'::regclass AND a.attname = 'location';
            """, connection);
        await using var reader = await command.ExecuteReaderAsync();

        (await reader.ReadAsync()).Should().BeTrue();
        reader.GetString(0).Should().Be("s");
        reader.GetString(1).Should().Contain("st_makepoint").And.Contain("longitude").And.Contain("latitude");
    }

    [Fact]
    public async Task SaveChanges_ComputesLocationFromCoordinates()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_insert");
        var venue = Venue.CreateManually("National Stadium", coordinates: DomainCoordinates.Create(52.2297, 21.0122).Value).Value;

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            db.Venues.Add(venue);
            await db.SaveChangesAsync();

            // The generated value is read back on save.
            AssertPoint(db.Entry(venue).Property<Point?>("Location").CurrentValue, longitude: 21.0122, latitude: 52.2297);
        }

        AssertPoint(await ReadLocationAsync(provider, venue.Id), longitude: 21.0122, latitude: 52.2297);
    }

    [Fact]
    public async Task SaveChanges_RecomputesLocation_WhenCoordinatesChange()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_update");
        var venue = Venue.CreateManually("Arena", coordinates: DomainCoordinates.Create(50.0, 19.0).Value).Value;

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            db.Venues.Add(venue);
            await db.SaveChangesAsync();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var stored = await db.Venues.SingleAsync(v => v.Id == venue.Id);
            stored.SetLocationManually(null, DomainCoordinates.Create(54.352, 18.6466).Value).IsSuccess.Should().BeTrue();
            await db.SaveChangesAsync();
        }

        AssertPoint(await ReadLocationAsync(provider, venue.Id), longitude: 18.6466, latitude: 54.352);
    }

    [Fact]
    public async Task SaveChanges_ClearsLocation_WhenCoordinatesRemoved()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_clear");
        var venue = Venue.CreateFromProvider(
            "Hall",
            TestProviders.Ref("hall-1", "thesportsdb"),
            coordinates: DomainCoordinates.Create(50.0, 19.0).Value).Value;

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            db.Venues.Add(venue);
            await db.SaveChangesAsync();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var stored = await db.Venues.SingleAsync(v => v.Id == venue.Id);
            stored.SyncExternalData("Hall Updated", coordinates: null).IsSuccess.Should().BeTrue();
            await db.SaveChangesAsync();
        }

        (await ReadLocationAsync(provider, venue.Id)).Should().BeNull();
    }

    private static async Task<Point?> ReadLocationAsync(IServiceProvider provider, VenueId venueId)
    {
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();

        return await db.Venues
            .Where(v => v.Id == venueId)
            .Select(v => EF.Property<Point?>(v, "Location"))
            .SingleAsync();
    }

    private static void AssertPoint(Point? location, double longitude, double latitude)
    {
        location.Should().NotBeNull();
        location!.SRID.Should().Be(4326);
        location.X.Should().Be(longitude);
        location.Y.Should().Be(latitude);
    }
}
