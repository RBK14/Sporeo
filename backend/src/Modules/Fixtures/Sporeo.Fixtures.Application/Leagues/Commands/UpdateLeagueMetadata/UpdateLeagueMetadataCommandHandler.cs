using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Leagues.Common;

namespace Sporeo.Fixtures.Application.Leagues.Commands.UpdateLeagueMetadata;

internal sealed class UpdateLeagueMetadataCommandHandler(LeagueLock leagueLock)
    : ICommandHandler<UpdateLeagueMetadataCommand>
{
    public async Task<Result> Handle(UpdateLeagueMetadataCommand request, CancellationToken cancellationToken)
    {
        var leagueResult = await leagueLock.LockAndLoadAsync(request.LeagueId, cancellationToken);
        if (leagueResult.IsFailure)
            return leagueResult;

        var league = leagueResult.Value;

        // The sport stays as it is; moving a league to another sport is not an admin correction.
        return league.UpdateManually(request.Metadata.Name, request.Metadata.Country, league.SportId);
    }
}
