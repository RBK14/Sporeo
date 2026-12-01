// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Contracts.Venues.Requests;

/// <summary>
/// Body for manually setting the location of a venue. Replaces the coordinates and address as a whole
/// and locks the venue from external synchronization.
/// </summary>
/// <param name="Latitude">The latitude in degrees, between -90 and 90; required.</param>
/// <param name="Longitude">The longitude in degrees, between -180 and 180; required.</param>
/// <param name="Street">The street of the venue address, if known.</param>
/// <param name="City">The city of the venue address, if known.</param>
/// <param name="Country">The country of the venue address; required when a street or city is given.</param>
public sealed record UpdateVenueCoordinatesRequest(
    double? Latitude,
    double? Longitude,
    string? Street,
    string? City,
    string? Country);
