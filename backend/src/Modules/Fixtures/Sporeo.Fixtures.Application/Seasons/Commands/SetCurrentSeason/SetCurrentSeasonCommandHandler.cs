// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Seasons.Common;
using Sporeo.Fixtures.Application.Seasons.Data;
using Sporeo.Fixtures.Domain.Common;

namespace Sporeo.Fixtures.Application.Seasons.Commands.SetCurrentSeason;

internal sealed class SetCurrentSeasonCommandHandler(
    ISeasonRepository seasonRepository,
    IAggregateLock aggregateLock,
    CurrentSeasonSwitch currentSeasonSwitch)
    : ICommandHandler<SetCurrentSeasonCommand>
{
    public async Task<Result> Handle(SetCurrentSeasonCommand request, CancellationToken cancellationToken)
    {
        // Only the league is read before the lock, so no season is tracked with the state from before a concurrent commit.
        var leagueId = await seasonRepository.GetLeagueIdIncludingDeletedAsync(request.SeasonId, cancellationToken);
        if (leagueId is null)
            return Result.Failure(Errors.Season.NotFound(request.SeasonId));

        var lockResult = await aggregateLock.AcquireLeaguesAsync([leagueId], LockPurpose.AdminCommand, cancellationToken);
        if (lockResult.IsFailure)
            return lockResult;

        var seasonsOfLeague = await seasonRepository.GetByLeagueIdAsync(leagueId, cancellationToken);

        // Deleted seasons are not loaded; deleting a league deletes its seasons too.
        var newCurrent = seasonsOfLeague.FirstOrDefault(season => season.Id == request.SeasonId);
        if (newCurrent is null)
            return Result.Failure(Errors.Season.Deleted);

        return await currentSeasonSwitch.SwitchAsync(seasonsOfLeague, newCurrent, cancellationToken);
    }
}
