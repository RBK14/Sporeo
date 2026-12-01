// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Contracts.Seasons.Requests;

/// <summary>
/// Route parameters for making the season the current season of its league.
/// </summary>
/// <param name="SeasonId">The identifier of the season that becomes current.</param>
public sealed record SetCurrentSeasonRequest(Guid SeasonId);
