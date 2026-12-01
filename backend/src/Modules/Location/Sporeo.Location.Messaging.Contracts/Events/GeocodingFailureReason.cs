// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Location.Messaging.Contracts.Events;

/// <summary>
/// Why the location of a venue could not be resolved.
/// </summary>
public enum GeocodingFailureReason
{
    /// <summary>
    /// The geocoding provider found no location for the venue.
    /// </summary>
    NotFound,

    /// <summary>
    /// The provider answered, but its answer could not be used.
    /// </summary>
    Failed
}
