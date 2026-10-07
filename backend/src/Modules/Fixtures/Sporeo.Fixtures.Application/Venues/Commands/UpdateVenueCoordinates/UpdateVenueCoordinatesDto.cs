namespace Sporeo.Fixtures.Application.Venues.Commands.UpdateVenueCoordinates;

/// <summary>
/// Manually entered venue location for <see cref="UpdateVenueCoordinatesCommand"/>. Replaces the current location as a whole.
/// </summary>
/// <param name="Latitude">The latitude in degrees, between -90 and 90.</param>
/// <param name="Longitude">The longitude in degrees, between -180 and 180.</param>
/// <param name="Street">The street of the venue address, if known.</param>
/// <param name="City">The city of the venue address, if known.</param>
/// <param name="Country">The country of the venue address; when omitted, the venue has no address.</param>
public sealed record UpdateVenueCoordinatesDto(
    double Latitude,
    double Longitude,
    string? Street,
    string? City,
    string? Country);
