// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Location.Contracts.Search.Responses;

/// <summary>
/// The location of a selected suggestion.
/// </summary>
/// <param name="PlaceId">The provider place identifier.</param>
/// <param name="FormattedAddress">The human-readable address of the place, if known.</param>
/// <param name="Latitude">The latitude in decimal degrees.</param>
/// <param name="Longitude">The longitude in decimal degrees.</param>
public sealed record LocationDetailsResponse(
    string PlaceId,
    string? FormattedAddress,
    double Latitude,
    double Longitude);
