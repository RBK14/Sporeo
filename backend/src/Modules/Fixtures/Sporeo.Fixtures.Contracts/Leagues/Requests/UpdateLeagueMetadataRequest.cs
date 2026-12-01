// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Contracts.Leagues.Requests;

/// <summary>
/// Body for manually correcting a league. Replaces the name and country as a whole
/// and locks the league from external synchronization.
/// </summary>
/// <param name="Name">The display name of the league.</param>
/// <param name="Country">The country in which the league operates, or <see langword="null"/> to clear it.</param>
public sealed record UpdateLeagueMetadataRequest(string Name, string? Country);
