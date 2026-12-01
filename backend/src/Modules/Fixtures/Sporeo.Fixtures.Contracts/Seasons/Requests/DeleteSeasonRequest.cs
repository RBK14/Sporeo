// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Contracts.Seasons.Requests;

/// <summary>
/// Route parameters for soft-deleting the season together with its fixtures.
/// </summary>
/// <param name="SeasonId">The identifier of the season to delete.</param>
public sealed record DeleteSeasonRequest(Guid SeasonId);
