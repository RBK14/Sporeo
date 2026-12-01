// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Contracts.Venues.Responses;

/// <summary>
/// Outcome of queuing venues for another geocoding attempt.
/// </summary>
/// <param name="Queued">The number of venues queued for geocoding.</param>
/// <param name="Skipped">The number of venues skipped because they are unknown, deleted or already have coordinates.</param>
public sealed record RetryVenueGeocodingResponse(int Queued, int Skipped);
