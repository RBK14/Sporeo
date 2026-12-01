// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatch;

/// <summary>
/// Saves a batch of fixtures and related venues fetched from the provider of a single league.
/// </summary>
/// <param name="LeagueId">The internal identifier of the league the fixtures belong to.</param>
/// <param name="Fixtures">The provider payloads to upsert.</param>
/// <remarks>
/// Only persists: fetching is done by the caller through <see cref="IExternalProviderGateway"/>.
/// Seasons are ensured first in a fresh DI scope (committed by <c>CommitBehavior</c>) so fixture
/// chunks can safely reference new season ids. The orchestrator then splits the payload into
/// isolated chunks; each chunk runs in its own scope / <c>DbContext</c> and is committed independently.
/// Domain and item-level failures produce a partial-success report; infrastructure failures propagate.
/// </remarks>
public sealed record SyncFixturesBatchCommand(
    LeagueId LeagueId,
    IReadOnlyList<ExternalProviderFixtureDto> Fixtures) : ICommand<SyncBatchResultDto>
{
    /// <summary>
    /// Maximum number of fixtures accepted in a single command.
    /// </summary>
    public const int MaxBatchSize = 5_000;

    /// <summary>
    /// Number of fixtures processed per isolated chunk / unit of work.
    /// </summary>
    public const int ChunkSize = 100;
}
