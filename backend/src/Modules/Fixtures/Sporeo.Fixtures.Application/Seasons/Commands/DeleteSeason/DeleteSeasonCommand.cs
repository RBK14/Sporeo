// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;

namespace Sporeo.Fixtures.Application.Seasons.Commands.DeleteSeason;

/// <summary>
/// Soft-deletes the season together with its fixtures.
/// Runs in an explicit transaction because the affected leagues are locked against synchronization.
/// Idempotent: deleting an already deleted season succeeds without further changes.
/// </summary>
/// <param name="SeasonId">The identifier of the season to delete.</param>
public sealed record DeleteSeasonCommand(SeasonId SeasonId) : ICommand, ITransactionalCommand;
