// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.ChangeFixtureStatus;

/// <summary>
/// Changes the status of a fixture regardless of the provider data and locks it from external synchronization.
/// Allowed transitions are defined by the domain (a cancelled fixture can be restored, a finished one cannot be changed).
/// Runs in an explicit transaction because the fixture's league is locked against concurrent synchronization.
/// Idempotent: requesting the current status succeeds without changing it.
/// </summary>
/// <param name="FixtureId">The identifier of the fixture to change.</param>
/// <param name="Status">The requested status.</param>
public sealed record ChangeFixtureStatusCommand(FixtureId FixtureId, FixtureStatus Status) : ICommand, ITransactionalCommand;
