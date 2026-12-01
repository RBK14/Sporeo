// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Application.Sports.Commands.DeleteSport;

/// <summary>
/// Soft-deletes the sport together with its leagues, seasons and fixtures.
/// Runs in an explicit transaction because the affected leagues are locked against synchronization.
/// Idempotent: deleting an already deleted sport succeeds without further changes.
/// </summary>
/// <param name="SportId">The identifier of the sport to delete.</param>
public sealed record DeleteSportCommand(SportId SportId) : ICommand, ITransactionalCommand;
