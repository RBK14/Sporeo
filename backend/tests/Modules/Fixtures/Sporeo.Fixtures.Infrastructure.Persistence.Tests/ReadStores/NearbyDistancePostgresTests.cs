using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.Fixtures.Application.Fixtures.Queries.Common;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetNearbyFixtures;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;
using DomainCoordinates = Sporeo.Fixtures.Domain.Venues.ValueObjects.Coordinates;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

/// <summary>
/// Pins the nearby distances to the values SQL Server computed for the same points, so the move to PostGIS
/// is known to keep the geodetic (WGS 84 spheroid) distance to the centimeter.
/// </summary>
[Collection(FixturesPostgresCollection.Name)]
public sealed class NearbyDistancePostgresTests
{
    private const string DatabaseName = "sporeo_fixtures_nearby_distance_tests";
    private const double OriginLatitude = 52.2297;
    private const double OriginLongitude = 21.0122;
    private const double OneCentimeter = 0.01;

    // Latitude, longitude and the distance from the origin as the geography STDistance of SQL Server returned it.
    private static readonly (string Name, double Latitude, double Longitude, double Meters)[] References =
    [
        ("Origin", 52.2297, 21.0122, 0),
        ("North 500 m", 52.2342, 21.0122, 500.72290250768134),
        ("East 5 km", 52.2297, 21.0857, 5021.957307446046),
        ("South 40 km", 51.8700, 21.0122, 40023.207289663216),
        ("Northwest 67 km", 52.6500, 20.3000, 67326.79388402568),
        ("Southeast 97 km", 51.6000, 22.0000, 97613.41677789678)
    ];

    [Fact]
    public async Task GetNearbyFixtures_ShouldMatchSqlServerReferenceDistances_AndOrderByDistance()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync(DatabaseName);
        await SeedAsync(provider);
        var sender = provider.GetRequiredService<ISender>();

        var result = await sender.Send(new GetNearbyFixturesQuery(
            OriginLatitude, OriginLongitude, 100_000, new FixtureFilters()));

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().HaveCount(References.Length);
        result.Value.Should().BeInAscendingOrder(item => item.DistanceInMeters);

        foreach (var reference in References)
        {
            result.Value.Single(item => item.VenueName == reference.Name).DistanceInMeters
                .Should().BeApproximately(reference.Meters, OneCentimeter, reference.Name);
        }

        result.Value.Select(item => item.VenueName).Should().Equal(References.Select(reference => reference.Name));
    }

    [Fact]
    public async Task GetNearbyFixtures_ShouldExcludeVenuesBeyondTheRadius()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_radius");
        await SeedAsync(provider);
        var sender = provider.GetRequiredService<ISender>();

        var result = await sender.Send(new GetNearbyFixturesQuery(
            OriginLatitude, OriginLongitude, 70_000, new FixtureFilters()));

        result.IsSuccess.Should().BeTrue();
        result.Value.Select(item => item.VenueName).Should().Equal(
            References.Take(References.Length - 1).Select(reference => reference.Name));
        result.Value.Should().NotContain(item => item.VenueName == "Southeast 97 km");
    }

    private static async Task SeedAsync(ServiceProvider provider)
    {
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
        var sport = Sport.Create("Football").Value;
        db.Add(sport);

        var start = new DateTimeOffset(2026, 10, 1, 18, 0, 0, TimeSpan.Zero);
        foreach (var reference in References)
        {
            var venue = Venue.CreateManually(
                reference.Name,
                coordinates: DomainCoordinates.Create(reference.Latitude, reference.Longitude).Value).Value;
            var fixture = Fixture.CreateManually(sport.Id, null, null, $"Match at {reference.Name}", start).Value;
            fixture.AssignVenue(venue.Id);
            db.AddRange(venue, fixture);
        }

        await db.SaveChangesAsync();
    }
}
