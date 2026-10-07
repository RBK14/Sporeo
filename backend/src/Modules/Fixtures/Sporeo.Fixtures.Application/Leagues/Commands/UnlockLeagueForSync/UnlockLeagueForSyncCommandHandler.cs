using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common;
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

        var league = leagueResult.Value;

        // A manually created league is never matched by synchronization, so unlocking it would only hide that.
        if (string.IsNullOrWhiteSpace(league.ExternalProviderId))
            return Result.Failure(Errors.Sync.NotLinkedToProvider);

        return league.UnlockForSync();
    }
}
