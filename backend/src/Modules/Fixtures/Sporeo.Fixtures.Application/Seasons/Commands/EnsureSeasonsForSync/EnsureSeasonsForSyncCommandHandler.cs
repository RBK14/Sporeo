using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Seasons.Data;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Seasons;
using Sporeo.Fixtures.Domain.Seasons.Services;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;

namespace Sporeo.Fixtures.Application.Seasons.Commands.EnsureSeasonsForSync;

internal sealed class EnsureSeasonsForSyncCommandHandler(
    ISeasonRepository seasonRepository,
    ILeagueRepository leagueRepository,
    ICatalogLock catalogLock,
    IUnitOfWork unitOfWork)
    : ICommandHandler<EnsureSeasonsForSyncCommand, IReadOnlyDictionary<string, SeasonId>>
{
    public async Task<Result<IReadOnlyDictionary<string, SeasonId>>> Handle(
        EnsureSeasonsForSyncCommand request,
        CancellationToken cancellationToken)
    {
        var lockResult = await catalogLock.AcquireLeaguesAsync([request.LeagueId], LockPurpose.Synchronization, cancellationToken);
        if (lockResult.IsFailure)
            return Result.Failure<IReadOnlyDictionary<string, SeasonId>>(lockResult.Error);

        // The league may have been deleted after the batch started; no seasons may be created under it then.
        if (await leagueRepository.GetByIdAsync(request.LeagueId, cancellationToken) is null)
            return Result.Failure<IReadOnlyDictionary<string, SeasonId>>(Errors.League.NotFound(request.LeagueId));

        var existingSeasons = (await seasonRepository.GetByLeagueIdAsync(request.LeagueId, cancellationToken)).ToList();
        var seasonMap = existingSeasons.ToDictionary(season => season.Name, season => season.Id);

        // Seasons deleted on purpose are neither re-created nor mapped; the fixture upsert skips fixtures of unmapped seasons.
        var deletedSeasonNames = await seasonRepository.GetDeletedNamesByLeagueIdAsync(request.LeagueId, cancellationToken);

        var missingSeasonNames = request.SeasonNames
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Except(seasonMap.Keys)
            .Where(name => !deletedSeasonNames.Contains(name))
            .ToList();

        foreach (var seasonName in missingSeasonNames)
        {
            var createResult = Season.Create(request.LeagueId, seasonName);
            if (createResult.IsFailure)
                return Result.Failure<IReadOnlyDictionary<string, SeasonId>>(createResult.Error);

            var newSeason = createResult.Value;
            seasonRepository.Add(newSeason);
            existingSeasons.Add(newSeason);
            seasonMap[seasonName] = newSeason.Id;
        }

        if (request.NextFixtureDate.HasValue && !string.IsNullOrWhiteSpace(request.NextFixtureSeasonName))
        {
            var activeSeason = existingSeasons.FirstOrDefault(season => season.Name == request.NextFixtureSeasonName);

            if (activeSeason is not null)
            {
                var releaseResult = LeagueSeasons.ReleaseCurrent(existingSeasons, activeSeason);
                if (releaseResult.IsFailure)
                    return Result.Failure<IReadOnlyDictionary<string, SeasonId>>(releaseResult.Error);

                // One current season per league is a unique index, and EF orders the two updates by key, not by the
                // order above; the released season is written first, within this transaction and under the league lock.
                if (releaseResult.Value)
                    await unitOfWork.SaveChangesAsync(cancellationToken);

                var makeCurrentResult = LeagueSeasons.MakeCurrent(activeSeason);
                if (makeCurrentResult.IsFailure)
                    return Result.Failure<IReadOnlyDictionary<string, SeasonId>>(makeCurrentResult.Error);
            }
        }

        return Result.Success<IReadOnlyDictionary<string, SeasonId>>(seasonMap);
    }
}
