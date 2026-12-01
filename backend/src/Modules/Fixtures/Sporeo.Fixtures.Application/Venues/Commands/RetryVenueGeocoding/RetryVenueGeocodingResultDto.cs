// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Application.Venues.Commands.RetryVenueGeocoding;

/// <summary>
/// Outcome of <see cref="RetryVenueGeocodingCommand"/>.
/// </summary>
/// <param name="Queued">The number of venues queued for another geocoding attempt.</param>
/// <param name="Skipped">The number of venues skipped because they are unknown, deleted or already have coordinates.</param>
public sealed record RetryVenueGeocodingResultDto(int Queued, int Skipped);
