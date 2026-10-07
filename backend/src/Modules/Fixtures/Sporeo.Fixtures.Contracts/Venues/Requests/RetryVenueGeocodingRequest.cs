namespace Sporeo.Fixtures.Contracts.Venues.Requests;

/// <summary>
/// Body for queuing another geocoding attempt for venues without coordinates.
/// </summary>
/// <param name="VenueIds">The venues to geocode again; at most 100 per request.</param>
public sealed record RetryVenueGeocodingRequest(IReadOnlyList<Guid> VenueIds);
