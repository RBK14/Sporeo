using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatch;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatchChunk;

/// <summary>
/// Synchronizes a single isolated chunk of fixtures within one unit of work.
/// Runs in an explicit transaction because the league is locked against concurrent deletion.
/// </summary>
internal sealed record SyncFixturesBatchChunkCommand(
    string ProviderName,
    SportId SportId,
    LeagueId LeagueId,
    IReadOnlyDictionary<string, SeasonId> SeasonMap,
    IReadOnlyList<ExternalProviderFixtureDto> Fixtures) : ICommand<SyncBatchResultDto>, ITransactionalCommand;
