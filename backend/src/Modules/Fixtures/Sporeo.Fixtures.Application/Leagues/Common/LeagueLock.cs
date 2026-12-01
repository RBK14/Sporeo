// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;

namespace Sporeo.Fixtures.Application.Leagues.Common;

/// <summary>
/// Locks a league and only then loads it for modification, so an admin change cannot interleave with
/// a league deletion, a catalog monitoring update or a fixture synchronization of that league.
/// </summary>
/// <remarks>
/// The league is loaded after the lock, because a tracked entity loaded earlier would keep the state from before
/// a concurrent commit. Callers must run as a transactional command.
/// </remarks>
internal sealed class LeagueLock(
    ILeagueRepository leagueRepository,
    IAggregateLock aggregateLock)
{
    /// <summary>
    /// Locks the league and loads it, including a soft-deleted one so the domain can report the deletion.
    /// </summary>
    /// <param name="leagueId">The league to load.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The tracked league, or a failure when it does not exist or the lock cannot be acquired.</returns>
    public async Task<Result<League>> LockAndLoadAsync(LeagueId leagueId, CancellationToken cancellationToken)
    {
        var lockResult = await aggregateLock.AcquireLeaguesAsync([leagueId], LockPurpose.AdminCommand, cancellationToken);
        if (lockResult.IsFailure)
            return Result.Failure<League>(lockResult.Error);

        var league = await leagueRepository.GetByIdIncludingDeletedAsync(leagueId, cancellationToken);
        if (league is null)
            return Result.Failure<League>(Errors.League.NotFound(leagueId));

        return league;
    }
}
