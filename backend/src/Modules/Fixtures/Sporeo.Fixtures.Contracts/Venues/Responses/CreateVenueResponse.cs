namespace Sporeo.Fixtures.Contracts.Venues.Responses;

/// <summary>
/// Response returned after successfully creating a venue.
/// </summary>
/// <param name="Id">The identifier of the newly created venue.</param>
public sealed record CreateVenueResponse(Guid Id);
