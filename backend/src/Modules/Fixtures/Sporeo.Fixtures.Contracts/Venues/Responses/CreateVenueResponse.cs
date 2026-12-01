// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Contracts.Venues.Responses;

/// <summary>
/// Response returned after successfully creating a venue.
/// </summary>
/// <param name="Id">The identifier of the newly created venue.</param>
public sealed record CreateVenueResponse(Guid Id);
