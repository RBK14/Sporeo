// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Domain.Common;

namespace Sporeo.Fixtures.Domain.Seasons.Services;

/// <summary>
/// Enforces rules that span all seasons of a league, which are separate aggregates.
/// </summary>
/// <remarks>
/// A league has at most one current season, which the database enforces with a unique index. Switching the current
/// season is therefore done in two steps: <see cref="ReleaseCurrent"/>, then <see cref="Season.MarkAsCurrent"/>. When the first
/// step releases a season, the caller must persist that change before the second step, because the order of changes
/// in memory does not decide the order in which they are written.
/// </remarks>
public static class LeagueSeasons
{
    /// <summary>
    /// Releases every current season of the league other than <paramref name="newCurrent"/>.
    /// </summary>
    /// <param name="seasonsOfLeague">All non-deleted seasons of the league, including <paramref name="newCurrent"/>.</param>
    /// <param name="newCurrent">The season that is about to become current.</param>
    /// <returns>
    /// A successful result with <see langword="true"/> when a season was released and the change must be persisted before
    /// <see cref="Season.MarkAsCurrent"/>; <see langword="false"/> when no other season was current. A failure when the seasons belong
    /// to different leagues, <paramref name="newCurrent"/> is not one of them, or a season cannot be modified.
    /// </returns>
    public static Result<bool> ReleaseCurrent(IReadOnlyCollection<Season> seasonsOfLeague, Season newCurrent)
    {
        if (!seasonsOfLeague.Contains(newCurrent)
            || seasonsOfLeague.Any(season => season.LeagueId != newCurrent.LeagueId))
        {
            return Result.Failure<bool>(Errors.Season.InconsistentHierarchy);
        }

        var released = false;
        foreach (var previous in seasonsOfLeague.Where(season => season.IsCurrent && season != newCurrent))
        {
            var unmarkResult = previous.UnmarkAsCurrent();
            if (unmarkResult.IsFailure)
                return Result.Failure<bool>(unmarkResult.Error);

            released = true;
        }

        return released;
    }
}
