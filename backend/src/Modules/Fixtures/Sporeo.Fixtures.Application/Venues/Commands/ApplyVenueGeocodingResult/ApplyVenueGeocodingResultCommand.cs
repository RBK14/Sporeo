using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Venues.Enums;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Venues.Commands.ApplyVenueGeocodingResult;

/// <summary>
/// Stores the outcome of a geocoding call on the venue. Exactly one of <paramref name="Location"/> and
/// <paramref name="Failure"/> is set.
/// Runs in an explicit transaction because the venue is locked, so the result cannot overwrite coordinates
/// that an administrator or a synchronization stored while the geocoding call was running.
/// </summary>
/// <remarks>
/// Idempotent, so it can be sent again for a message delivered more than once: a venue that already has
/// coordinates keeps them and is never marked as failed.
/// </remarks>
/// <param name="VenueId">The geocoded venue.</param>
/// <param name="Location">The resolved location, when geocoding succeeded.</param>
/// <param name="Failure">The failure outcome, when geocoding failed.</param>
public sealed record ApplyVenueGeocodingResultCommand(
    VenueId VenueId,
    GeocodedVenueLocation? Location,
    GeocodingFailure? Failure) : ICommand, ITransactionalCommand;

/// <summary>
/// A location resolved by the Location service.
/// </summary>
/// <param name="Latitude">The latitude in decimal degrees.</param>
/// <param name="Longitude">The longitude in decimal degrees.</param>
/// <param name="Street">The street returned by the geocoder, if any.</param>
/// <param name="City">The city returned by the geocoder, if any.</param>
/// <param name="Country">The country returned by the geocoder; the address is used only when it is set.</param>
public sealed record GeocodedVenueLocation(
    double Latitude,
    double Longitude,
    string? Street,
    string? City,
    string? Country);

/// <summary>
/// A failed geocoding outcome recorded on the venue.
/// </summary>
/// <param name="Status">Either <see cref="GeocodingStatus.NotFound"/> or <see cref="GeocodingStatus.Failed"/>.</param>
/// <param name="ErrorCode">The error code reported by the geocoding service.</param>
public sealed record GeocodingFailure(GeocodingStatus Status, string ErrorCode);
