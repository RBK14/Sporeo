using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Leagues.Common;

namespace Sporeo.Fixtures.Application.Leagues.Commands.UnlockLeagueForSync;

internal sealed class UnlockLeagueForSyncCommandHandler(LeagueLock leagueLock)
    : ICommandHandler<UnlockLeagueForSyncCommand>
{
    public async Task<Result> Handle(UnlockLeagueForSyncCommand request, CancellationToken cancellationToken)
    {
        var leagueResult = await leagueLock.LockAndLoadAsync(request.LeagueId, cancellationToken);
        if (leagueResult.IsFailure)
            return leagueResult;

        return leagueResult.Value.UnlockForSync();
    }
}
