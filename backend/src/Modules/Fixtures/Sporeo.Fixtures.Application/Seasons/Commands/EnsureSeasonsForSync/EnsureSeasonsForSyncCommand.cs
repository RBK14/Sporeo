// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;

namespace Sporeo.Fixtures.Application.Seasons.Commands.EnsureSeasonsForSync;

/// <summary>
/// Ensures seasons for a league exist and returns a name-to-id map for fixture sync.
/// Intended to run in an isolated DI scope so <c>CommitBehavior</c> persists seasons
/// before fixture chunks reference them.
/// Runs in an explicit transaction because the league is locked against concurrent deletion.
/// </summary>
internal sealed record EnsureSeasonsForSyncCommand(
    LeagueId LeagueId,
    IReadOnlyList<string> SeasonNames,
    DateTimeOffset? NextFixtureDate,
    string? NextFixtureSeasonName) : ICommand<IReadOnlyDictionary<string, SeasonId>>, ITransactionalCommand;
