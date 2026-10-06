using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Seasons.Data;
using Sporeo.Fixtures.Domain.Seasons;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;

namespace Sporeo.Fixtures.Application.Seasons.Commands.EnsureSeasonsForSync;

internal sealed class EnsureSeasonsForSyncCommandHandler(
    ISeasonRepository seasonRepository)
    : ICommandHandler<EnsureSeasonsForSyncCommand, IReadOnlyDictionary<string, SeasonId>>
{
    public async Task<Result<IReadOnlyDictionary<string, SeasonId>>> Handle(
        EnsureSeasonsForSyncCommand request,
        CancellationToken cancellationToken)
    {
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

            if (activeSeason is not null && !activeSeason.IsCurrent)
            {
                foreach (var previousSeason in existingSeasons.Where(season => season.IsCurrent && season.Id != activeSeason.Id))
                {
                    previousSeason.UnmarkAsCurrent();
                }

                activeSeason.MarkAsCurrent();
            }
        }

        return Result.Success<IReadOnlyDictionary<string, SeasonId>>(seasonMap);
    }
}
