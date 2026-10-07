using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Domain.Common;

namespace Sporeo.Fixtures.Domain.Seasons.Services;

/// <summary>
/// Enforces rules that span all seasons of a league, which are separate aggregates.
/// </summary>
public static class LeagueSeasons
{
    /// <summary>
    /// Makes <paramref name="newCurrent"/> the only current season of its league.
    /// </summary>
    /// <param name="seasonsOfLeague">All non-deleted seasons of the league, including <paramref name="newCurrent"/>.</param>
    /// <param name="newCurrent">The season that becomes current.</param>
    /// <returns>
    /// A successful result when <paramref name="newCurrent"/> is the current season; otherwise, a failure when the seasons
    /// belong to different leagues, <paramref name="newCurrent"/> is not one of them, or a season cannot be modified.
    /// A no-op when <paramref name="newCurrent"/> already is the only current season.
    /// </returns>
    public static Result SwitchCurrent(IReadOnlyCollection<Season> seasonsOfLeague, Season newCurrent)
    {
        if (!seasonsOfLeague.Contains(newCurrent)
            || seasonsOfLeague.Any(season => season.LeagueId != newCurrent.LeagueId))
        {
            return Result.Failure(Errors.Season.InconsistentHierarchy);
        }

        // Unmarked first, so a league never has two current seasons at once.
        foreach (var previous in seasonsOfLeague.Where(season => season.IsCurrent && season != newCurrent))
        {
            var unmarkResult = previous.UnmarkAsCurrent();
            if (unmarkResult.IsFailure)
                return unmarkResult;
        }

        return newCurrent.IsCurrent ? Result.Success() : newCurrent.MarkAsCurrent();
    }
}
