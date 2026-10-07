using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Application.Venues.Abstractions;
using Sporeo.Fixtures.Domain.Venues.Enums;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Venues.Commands.ApplyVenueGeocodingResult;

/// <summary>
/// Stores the outcome of a geocoding call on the venue. Exactly one of <paramref name="Location"/> and
/// <paramref name="Failure"/> is set.
/// Runs in an explicit transaction because the venue is locked, so the result cannot overwrite coordinates
/// that an administrator or a synchronization stored while the geocoding call was running.
/// </summary>
/// <param name="VenueId">The geocoded venue.</param>
/// <param name="Location">The resolved location, when geocoding succeeded.</param>
/// <param name="Failure">The failure outcome, when geocoding failed.</param>
internal sealed record ApplyVenueGeocodingResultCommand(
    VenueId VenueId,
    GeocodedLocation? Location,
    GeocodingFailure? Failure) : ICommand, ITransactionalCommand;

/// <summary>
/// A failed geocoding outcome recorded on the venue.
/// </summary>
/// <param name="Status">Either <see cref="GeocodingStatus.NotFound"/> or <see cref="GeocodingStatus.Failed"/>.</param>
/// <param name="ErrorCode">The error code reported by the geocoding service.</param>
internal sealed record GeocodingFailure(GeocodingStatus Status, string ErrorCode);
