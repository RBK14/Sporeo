// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Contracts.Leagues.Requests;

/// <summary>
/// Route parameters for soft-deleting the league together with its seasons and fixtures.
/// </summary>
/// <param name="LeagueId">The identifier of the league to delete.</param>
public sealed record DeleteLeagueRequest(Guid LeagueId);
