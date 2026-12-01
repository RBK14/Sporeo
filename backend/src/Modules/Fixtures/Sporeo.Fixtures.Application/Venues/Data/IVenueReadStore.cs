// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Application.Venues.Queries.GetVenueDetails;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Venues.Data;

/// <summary>
/// Read-model port for venue detail queries.
/// </summary>
public interface IVenueReadStore
{
    /// <summary>
    /// Gets venue details by identifier.
    /// </summary>
    Task<VenueDetailsReadModel?> GetVenueDetailsAsync(
        VenueId venueId,
        CancellationToken cancellationToken = default);
}
