namespace Sporeo.Fixtures.Contracts.Venues.Requests;

/// <summary>
/// Body for manually correcting a venue. Replaces the name and locks the venue from external synchronization;
/// the location is set with the location endpoint.
/// </summary>
/// <param name="Name">The display name of the venue.</param>
public sealed record UpdateVenueMetadataRequest(string Name);
