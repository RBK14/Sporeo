// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;

namespace Sporeo.Fixtures.Application.Leagues.Commands.UpdateLeagueMetadata;

/// <summary>
/// Corrects the name and country of a league and locks it from external synchronization.
/// The manually entered values replace the current ones as a whole.
/// Runs in an explicit transaction because the league is locked against concurrent deletion and catalog updates.
/// Idempotent: repeating the request with the same data leaves the league unchanged.
/// </summary>
/// <param name="LeagueId">The identifier of the league to update.</param>
/// <param name="Name">The display name of the league.</param>
/// <param name="Country">The country in which the league operates, or <see langword="null"/> to clear it.</param>
public sealed record UpdateLeagueMetadataCommand(LeagueId LeagueId, string Name, string? Country)
    : ICommand, ITransactionalCommand;
