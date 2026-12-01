// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Domain.Leagues.ValueObjects;

namespace Sporeo.Fixtures.Application.Leagues.ReadModels;

/// <summary>
/// Represents a read-model for a monitored league that requires synchronization.
/// </summary>
/// <param name="LeagueId">The internal league identifier.</param>
public sealed record MonitoredLeagueForSyncReadModel(LeagueId LeagueId);
