// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Application.Venues.Data;

/// <summary>
/// The venue data sent to the Location service for geocoding, read without tracking the venue.
/// </summary>
/// <param name="Name">The display name of the venue.</param>
/// <param name="Street">The street of the venue address, if known.</param>
/// <param name="City">The city of the venue address, if known.</param>
/// <param name="Country">The country of the venue address, if known.</param>
/// <param name="HasCoordinates">Whether the venue already has coordinates and needs no geocoding.</param>
public sealed record VenueGeocodingInput(
    string Name,
    string? Street,
    string? City,
    string? Country,
    bool HasCoordinates);
