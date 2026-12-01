// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.UnlockFixtureForSync;

/// <summary>
/// Clears the manual-edit flag of a fixture, so background synchronization applies provider data to it again.
/// Runs in an explicit transaction because the fixture's league is locked against concurrent synchronization.
/// Idempotent: unlocking a fixture that is not locked succeeds without further changes.
/// </summary>
/// <param name="FixtureId">The identifier of the fixture to unlock.</param>
public sealed record UnlockFixtureForSyncCommand(FixtureId FixtureId) : ICommand, ITransactionalCommand;
