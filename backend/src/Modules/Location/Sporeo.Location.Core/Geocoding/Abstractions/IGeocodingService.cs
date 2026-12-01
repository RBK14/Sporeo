// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Location.Core.Geocoding.Model;

namespace Sporeo.Location.Core.Geocoding.Abstractions;

/// <summary>
/// Port for resolving geographic coordinates and addresses for venues.
/// </summary>
public interface IGeocodingService
{
    /// <summary>
    /// Resolves a venue location from its name and optional address parts.
    /// </summary>
    /// <param name="venueName">The venue display name.</param>
    /// <param name="street">The street address, if known.</param>
    /// <param name="city">The city, if known.</param>
    /// <param name="country">The country, if known.</param>
    /// <param name="ignoreCachedMiss">
    /// Whether to query the provider again even when an earlier lookup of the same address found nothing,
    /// for example when an administrator retries geocoding.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A successful geocoded location, or a typed failure.</returns>
    Task<Result<GeocodedLocation>> GetVenueLocationAsync(
        string venueName,
        string? street,
        string? city,
        string? country,
        bool ignoreCachedMiss = false,
        CancellationToken cancellationToken = default);
}
