// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Location.Messaging.Contracts.Events;

/// <summary>
/// Published when the Location service has resolved the location of a venue.
/// </summary>
/// <remarks>
/// Part of the contract between services: the namespace and the type name form the message type on the broker,
/// so renaming or moving this type breaks consumers that are already deployed.
/// </remarks>
/// <param name="VenueId">The identifier of the venue taken from the command.</param>
/// <param name="Latitude">The latitude in decimal degrees, in the range -90 to 90.</param>
/// <param name="Longitude">The longitude in decimal degrees, in the range -180 to 180.</param>
/// <param name="Street">The street returned by the geocoder, if any.</param>
/// <param name="City">The city returned by the geocoder, if any.</param>
/// <param name="Country">
/// The country returned by the geocoder, if any. The address is present only when the country is set.
/// </param>
public sealed record VenueGeocodedIntegrationEvent(
    Guid VenueId,
    double Latitude,
    double Longitude,
    string? Street,
    string? City,
    string? Country);
