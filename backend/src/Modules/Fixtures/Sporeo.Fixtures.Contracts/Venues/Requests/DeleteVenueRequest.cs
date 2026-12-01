// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Contracts.Venues.Requests;

/// <summary>
/// Route parameters for soft-deleting the venue and unassigns it from fixtures that have not been played yet.
/// </summary>
/// <param name="VenueId">The identifier of the venue to delete.</param>
public sealed record DeleteVenueRequest(Guid VenueId);
