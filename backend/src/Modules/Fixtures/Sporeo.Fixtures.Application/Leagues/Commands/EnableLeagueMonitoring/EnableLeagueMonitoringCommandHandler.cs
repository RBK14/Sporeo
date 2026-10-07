using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Leagues.Common;

namespace Sporeo.Fixtures.Application.Leagues.Commands.EnableLeagueMonitoring;

internal sealed class EnableLeagueMonitoringCommandHandler(LeagueLock leagueLock)
    : ICommandHandler<EnableLeagueMonitoringCommand>
{
    public async Task<Result> Handle(EnableLeagueMonitoringCommand request, CancellationToken cancellationToken)
    {
        var leagueResult = await leagueLock.LockAndLoadAsync(request.LeagueId, cancellationToken);
        if (leagueResult.IsFailure)
            return leagueResult;

        return leagueResult.Value.ChangeMonitoringStatus(true);
    }
}
