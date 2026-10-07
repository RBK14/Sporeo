using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common;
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

        var league = leagueResult.Value;

        // Fixtures are fetched by the provider league identifier, so a manual league would be monitored with no effect.
        if (string.IsNullOrWhiteSpace(league.ExternalProviderName) || string.IsNullOrWhiteSpace(league.ExternalProviderId))
            return Result.Failure(Errors.Sync.NotLinkedToProvider);

        return league.ChangeMonitoringStatus(true);
    }
}
