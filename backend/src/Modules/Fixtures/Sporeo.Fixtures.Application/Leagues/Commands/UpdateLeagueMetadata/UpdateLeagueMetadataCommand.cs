using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;

namespace Sporeo.Fixtures.Application.Leagues.Commands.UpdateLeagueMetadata;

/// <summary>
/// Corrects the name and country of a league and locks it from external synchronization.
/// Runs in an explicit transaction because the league is locked against concurrent deletion and catalog updates.
/// Idempotent: repeating the request with the same data leaves the league unchanged.
/// </summary>
/// <param name="LeagueId">The identifier of the league to update.</param>
/// <param name="Metadata">The manually entered league data.</param>
public sealed record UpdateLeagueMetadataCommand(LeagueId LeagueId, UpdateLeagueMetadataDto Metadata)
    : ICommand, ITransactionalCommand;
