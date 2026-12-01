// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Common.Locking;

/// <summary>
/// Serializes work on aggregates (deleting them, creating children under them, synchronizing their fixtures)
/// so that a deletion cannot interleave with a write that would attach new data to the deleted aggregate.
/// </summary>
/// <remarks>
/// Locks are held until the current transaction ends, so callers must run as an
/// <see cref="Sporeo.BuildingBlocks.Application.Abstractions.Execution.ITransactionalCommand"/>.
/// To prevent deadlocks, a caller that needs several kinds must acquire them in the order
/// sports, then leagues, then venues; ids of one kind are ordered by the implementation.
/// </remarks>
public interface IAggregateLock
{
    /// <summary>
    /// Acquires exclusive locks for the given sports.
    /// </summary>
    /// <param name="sportIds">The sports to lock. Duplicates are ignored.</param>
    /// <param name="purpose">Decides the total time to wait for all the locks of this call.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A successful result when all locks are held; otherwise, <see cref="Errors.Locking.ResourceBusy"/>.</returns>
    Task<Result> AcquireSportsAsync(
        IEnumerable<SportId> sportIds,
        LockPurpose purpose,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Acquires exclusive locks for the given leagues.
    /// </summary>
    /// <param name="leagueIds">The leagues to lock. Duplicates are ignored.</param>
    /// <param name="purpose">Decides the total time to wait for all the locks of this call.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A successful result when all locks are held; otherwise, <see cref="Errors.Locking.ResourceBusy"/>.</returns>
    Task<Result> AcquireLeaguesAsync(
        IEnumerable<LeagueId> leagueIds,
        LockPurpose purpose,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Acquires exclusive locks for the given venues.
    /// </summary>
    /// <param name="venueIds">The venues to lock. Duplicates are ignored.</param>
    /// <param name="purpose">Decides the total time to wait for all the locks of this call.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A successful result when all locks are held; otherwise, <see cref="Errors.Locking.ResourceBusy"/>.</returns>
    Task<Result> AcquireVenuesAsync(
        IEnumerable<VenueId> venueIds,
        LockPurpose purpose,
        CancellationToken cancellationToken = default);
}
