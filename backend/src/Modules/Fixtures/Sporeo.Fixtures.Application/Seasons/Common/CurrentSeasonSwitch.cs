// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Domain.Seasons;
using Sporeo.Fixtures.Domain.Seasons.Services;

namespace Sporeo.Fixtures.Application.Seasons.Common;

/// <summary>
/// Makes a season the current season of its league, persisting the steps in the order the database requires.
/// Used by fixture synchronization and by the admin command.
/// </summary>
/// <remarks>
/// Callers must hold the league lock and run as a transactional command, so the intermediate save is not visible
/// to other transactions and the switch cannot interleave with another one.
/// </remarks>
internal sealed class CurrentSeasonSwitch(IUnitOfWork unitOfWork)
{
    /// <summary>
    /// Releases the current season of the league, if it is another one, and marks <paramref name="newCurrent"/> current.
    /// </summary>
    /// <param name="seasonsOfLeague">All non-deleted seasons of the league, tracked, including <paramref name="newCurrent"/>.</param>
    /// <param name="newCurrent">The season that becomes current.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A successful result when the season is current; otherwise, the failure of a domain rule.</returns>
    public async Task<Result> SwitchAsync(
        IReadOnlyCollection<Season> seasonsOfLeague,
        Season newCurrent,
        CancellationToken cancellationToken)
    {
        var releaseResult = LeagueSeasons.ReleaseCurrent(seasonsOfLeague, newCurrent);
        if (releaseResult.IsFailure)
            return releaseResult;

        // One current season per league is a unique index, and EF orders the two updates by key, not by the
        // order above; the released season is written first, within the caller's transaction and under the league lock.
        if (releaseResult.Value)
            await unitOfWork.SaveChangesAsync(cancellationToken);

        return newCurrent.MarkAsCurrent();
    }
}
