using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Seasons.Data;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Seasons.Services;

namespace Sporeo.Fixtures.Application.Seasons.Commands.SetCurrentSeason;

internal sealed class SetCurrentSeasonCommandHandler(
    ISeasonRepository seasonRepository,
    ICatalogLock catalogLock,
    IUnitOfWork unitOfWork)
    : ICommandHandler<SetCurrentSeasonCommand>
{
    public async Task<Result> Handle(SetCurrentSeasonCommand request, CancellationToken cancellationToken)
    {
        // Only the league is read before the lock, so no season is tracked with the state from before a concurrent commit.
        var leagueId = await seasonRepository.GetLeagueIdIncludingDeletedAsync(request.SeasonId, cancellationToken);
        if (leagueId is null)
            return Result.Failure(Errors.Season.NotFound(request.SeasonId));

        var lockResult = await catalogLock.AcquireLeaguesAsync([leagueId], LockPurpose.AdminCommand, cancellationToken);
        if (lockResult.IsFailure)
            return lockResult;

        var seasonsOfLeague = await seasonRepository.GetByLeagueIdAsync(leagueId, cancellationToken);

        // Deleted seasons are not loaded; deleting a league deletes its seasons too.
        var newCurrent = seasonsOfLeague.FirstOrDefault(season => season.Id == request.SeasonId);
        if (newCurrent is null)
            return Result.Failure(Errors.Season.Deleted);

        var releaseResult = LeagueSeasons.ReleaseCurrent(seasonsOfLeague, newCurrent);
        if (releaseResult.IsFailure)
            return releaseResult;

        // One current season per league is a unique index, and EF orders the two updates by key, not by the
        // order above; the released season is written first, within this transaction and under the league lock.
        if (releaseResult.Value)
            await unitOfWork.SaveChangesAsync(cancellationToken);

        return LeagueSeasons.MakeCurrent(newCurrent);
    }
}
