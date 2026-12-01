// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Location.Core.Common;

namespace Sporeo.Location.Core.Search.Model;

/// <summary>
/// The resolved location of a place selected from the search suggestions.
/// </summary>
/// <param name="PlaceId">The provider place identifier.</param>
/// <param name="FormattedAddress">The human-readable address of the place, if returned by the provider.</param>
/// <param name="Coordinates">The geographic coordinates of the place.</param>
public sealed record PlaceDetails(
    string PlaceId,
    string? FormattedAddress,
    Coordinates Coordinates);
