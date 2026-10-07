using Sporeo.BuildingBlocks.Domain.Events;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Domain.Venues.Events;

/// <summary>
/// Raised when an administrator requests another geocoding attempt for a venue without coordinates.
/// </summary>
/// <param name="VenueId">The identifier of the venue to geocode.</param>
public sealed record VenueGeocodingRequestedDomainEvent(VenueId VenueId) : DomainEvent;
