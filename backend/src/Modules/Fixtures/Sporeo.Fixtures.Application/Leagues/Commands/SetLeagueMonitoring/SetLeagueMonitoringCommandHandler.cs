// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Leagues.Common;

namespace Sporeo.Fixtures.Application.Leagues.Commands.SetLeagueMonitoring;

internal sealed class SetLeagueMonitoringCommandHandler(LeagueLock leagueLock)
    : ICommandHandler<SetLeagueMonitoringCommand>
{
    public async Task<Result> Handle(SetLeagueMonitoringCommand request, CancellationToken cancellationToken)
    {
        var leagueResult = await leagueLock.LockAndLoadAsync(request.LeagueId, cancellationToken);
        if (leagueResult.IsFailure)
            return leagueResult;

        return leagueResult.Value.ChangeMonitoringStatus(request.IsMonitored);
    }
}
