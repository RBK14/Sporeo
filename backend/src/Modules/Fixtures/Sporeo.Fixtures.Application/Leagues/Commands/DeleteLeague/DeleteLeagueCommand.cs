// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;

namespace Sporeo.Fixtures.Application.Leagues.Commands.DeleteLeague;

/// <summary>
/// Soft-deletes the league together with its seasons and fixtures.
/// Runs in an explicit transaction because the affected leagues are locked against synchronization.
/// Idempotent: deleting an already deleted league succeeds without further changes.
/// </summary>
/// <param name="LeagueId">The identifier of the league to delete.</param>
public sealed record DeleteLeagueCommand(LeagueId LeagueId) : ICommand, ITransactionalCommand;
