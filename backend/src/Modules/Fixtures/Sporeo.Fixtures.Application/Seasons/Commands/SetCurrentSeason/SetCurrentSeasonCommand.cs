// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;

namespace Sporeo.Fixtures.Application.Seasons.Commands.SetCurrentSeason;

/// <summary>
/// Makes the season the current season of its league and releases the previous current season.
/// Runs in an explicit transaction because the league is locked against synchronization and deletion.
/// Idempotent: making the current season current again succeeds without further changes.
/// </summary>
/// <remarks>
/// A later synchronization of a provider league may move the current season again, to the season of its next fixture.
/// </remarks>
/// <param name="SeasonId">The identifier of the season that becomes current.</param>
public sealed record SetCurrentSeasonCommand(SeasonId SeasonId) : ICommand, ITransactionalCommand;
