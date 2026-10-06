using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;

namespace Sporeo.Fixtures.Application.Common.Locking;

/// <summary>
/// Serializes work on a league (deleting it or its parents/children, synchronizing its fixtures)
/// so that a deletion cannot interleave with a running synchronization.
/// </summary>
/// <remarks>
/// Locks are held until the current transaction ends, so callers must run as an
/// <see cref="Sporeo.BuildingBlocks.Application.Abstractions.Execution.ITransactionalCommand"/>.
/// </remarks>
public interface ILeagueLock
{
    /// <summary>
    /// Acquires exclusive locks for the given leagues, waiting up to the configured timeout.
    /// </summary>
    /// <param name="leagueIds">The leagues to lock. Duplicates are ignored.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A successful result when all locks are held; otherwise, <see cref="Errors.Locking.LeagueBusy"/>.</returns>
    Task<Result> AcquireAsync(IEnumerable<LeagueId> leagueIds, CancellationToken cancellationToken = default);
}
