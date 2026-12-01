// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;

namespace Sporeo.Fixtures.Application.Leagues.Commands.SetLeagueMonitoring;

/// <summary>
/// Starts or stops synchronizing fixtures of a league. Enabling requires the league to be linked to an external provider
/// and triggers its initial synchronization.
/// Runs in an explicit transaction because the league is locked against concurrent deletion, catalog updates and synchronization.
/// Idempotent: enabling a monitored league succeeds without triggering another initial synchronization,
/// and disabling an unmonitored league succeeds without further changes.
/// </summary>
/// <param name="LeagueId">The identifier of the league.</param>
/// <param name="IsMonitored"><see langword="true"/> to start monitoring the league; <see langword="false"/> to stop it.</param>
public sealed record SetLeagueMonitoringCommand(LeagueId LeagueId, bool IsMonitored) : ICommand, ITransactionalCommand;
