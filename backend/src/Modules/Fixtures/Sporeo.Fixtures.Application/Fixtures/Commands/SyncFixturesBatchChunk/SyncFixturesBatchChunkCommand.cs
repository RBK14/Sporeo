// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatch;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatchChunk;

/// <summary>
/// Synchronizes a single isolated chunk of fixtures within one unit of work.
/// Runs in an explicit transaction because the league is locked against concurrent deletion.
/// </summary>
internal sealed record SyncFixturesBatchChunkCommand(
    ExternalProviderKey ProviderKey,
    SportId SportId,
    LeagueId LeagueId,
    IReadOnlyDictionary<string, SeasonId> SeasonMap,
    IReadOnlyList<ExternalProviderFixtureDto> Fixtures) : ICommand<SyncBatchResultDto>, ITransactionalCommand;
