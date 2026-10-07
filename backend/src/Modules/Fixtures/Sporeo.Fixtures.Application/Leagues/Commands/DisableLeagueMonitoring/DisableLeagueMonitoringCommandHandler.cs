using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Leagues.Common;

namespace Sporeo.Fixtures.Application.Leagues.Commands.DisableLeagueMonitoring;

internal sealed class DisableLeagueMonitoringCommandHandler(LeagueLock leagueLock)
    : ICommandHandler<DisableLeagueMonitoringCommand>
{
    public async Task<Result> Handle(DisableLeagueMonitoringCommand request, CancellationToken cancellationToken)
    {
        var leagueResult = await leagueLock.LockAndLoadAsync(request.LeagueId, cancellationToken);
        if (leagueResult.IsFailure)
            return leagueResult;

        return leagueResult.Value.ChangeMonitoringStatus(false);
    }
}
