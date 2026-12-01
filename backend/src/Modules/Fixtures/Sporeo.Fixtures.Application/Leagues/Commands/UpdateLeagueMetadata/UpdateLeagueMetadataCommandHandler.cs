// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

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

        return leagueResult.Value.UpdateManually(request.Name, request.Country);
    }
}
