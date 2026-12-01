// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;

namespace Sporeo.Fixtures.Application.Leagues.Commands.UnlockLeagueForSync;

/// <summary>
/// Clears the manual-edit flag of a league, so external synchronization may apply provider data to it again.
/// Runs in an explicit transaction because the league is locked against concurrent deletion, catalog updates and synchronization.
/// Idempotent: unlocking a league that is not locked succeeds without further changes.
/// </summary>
/// <param name="LeagueId">The identifier of the league.</param>
public sealed record UnlockLeagueForSyncCommand(LeagueId LeagueId) : ICommand, ITransactionalCommand;
