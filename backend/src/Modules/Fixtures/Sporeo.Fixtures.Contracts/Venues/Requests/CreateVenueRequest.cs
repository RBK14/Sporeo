// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Contracts.Venues.Requests;

/// <summary>
/// Request body for manually creating a venue. A venue created without coordinates is geocoded in the background.
/// </summary>
/// <param name="Name">The venue display name.</param>
/// <param name="Street">The street of the venue address, if known.</param>
/// <param name="City">The city of the venue address, if known.</param>
/// <param name="Country">The country of the venue address; required when a street or city is given.</param>
/// <param name="Latitude">The latitude in degrees, between -90 and 90; required when the longitude is given.</param>
/// <param name="Longitude">The longitude in degrees, between -180 and 180; required when the latitude is given.</param>
public sealed record CreateVenueRequest(
    string Name,
    string? Street,
    string? City,
    string? Country,
    double? Latitude,
    double? Longitude);
