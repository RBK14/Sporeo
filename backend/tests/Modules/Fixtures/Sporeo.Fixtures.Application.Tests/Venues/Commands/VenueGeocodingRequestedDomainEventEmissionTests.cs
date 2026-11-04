using FluentAssertions;
using Sporeo.Fixtures.Domain.Venues.Events;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using VenueAggregate = Sporeo.Fixtures.Domain.Venues.Venue;

namespace Sporeo.Fixtures.Application.Tests.Venues.Commands;

public sealed class VenueGeocodingRequestedDomainEventEmissionTests
{
    [Fact]
    public void CreateFromProvider_WithoutCoordinates_ShouldRequestFirstGeocoding()
    {
        var venue = VenueAggregate.CreateFromProvider(
            "Stadium",
            TestProviders.Ref("1", "thesportsdb"),
            Address.Create(null, "Warsaw", "Poland").Value).Value;

        venue.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<VenueGeocodingRequestedDomainEvent>()
            .Which.IgnoreCachedMiss.Should().BeFalse();
    }

    [Fact]
    public void CreateFromProvider_WithCoordinates_ShouldNotRequestGeocoding()
    {
        var venue = VenueAggregate.CreateFromProvider(
            "Stadium",
            TestProviders.Ref("1", "thesportsdb"),
            Address.Create(null, "Warsaw", "Poland").Value,
            Coordinates.Create(52.2, 21.0).Value).Value;

        venue.DomainEvents.Should().BeEmpty();
    }
}
