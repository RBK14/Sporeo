// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Domain.Leagues.ValueObjects;

namespace Sporeo.Fixtures.Application.Leagues.ReadModels;

/// <summary>
/// Represents a read-model for a monitored league with a current season.
/// </summary>
/// <param name="LeagueId">The internal league identifier.</param>
/// <param name="CurrentSeasonName">The name of the league's current season.</param>
public sealed record LeagueWithCurrentSeasonReadModel(
    LeagueId LeagueId,
    string CurrentSeasonName);
