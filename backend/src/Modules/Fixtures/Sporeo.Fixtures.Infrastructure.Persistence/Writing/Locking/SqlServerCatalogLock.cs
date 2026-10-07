using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Writing.Locking;

/// <summary>
/// Catalog lock backed by SQL Server application locks owned by the current transaction.
/// </summary>
internal sealed class SqlServerCatalogLock(
    FixturesDbContext dbContext,
    IOptions<CatalogLockOptions> options)
    : ICatalogLock
{
    private const string AcquireSql =
        "EXEC @ReturnCode = sp_getapplock @Resource = @Resource, @LockMode = 'Exclusive', " +
        "@LockOwner = 'Transaction', @LockTimeout = @LockTimeout;";

    public Task<Result> AcquireSportsAsync(
        IEnumerable<SportId> sportIds,
        LockPurpose purpose,
        CancellationToken cancellationToken = default) =>
        AcquireAsync("sport", sportIds.Select(id => id.Value), purpose, cancellationToken);

    public Task<Result> AcquireLeaguesAsync(
        IEnumerable<LeagueId> leagueIds,
        LockPurpose purpose,
        CancellationToken cancellationToken = default) =>
        AcquireAsync("league", leagueIds.Select(id => id.Value), purpose, cancellationToken);

    public Task<Result> AcquireVenuesAsync(
        IEnumerable<VenueId> venueIds,
        LockPurpose purpose,
        CancellationToken cancellationToken = default) =>
        AcquireAsync("venue", venueIds.Select(id => id.Value), purpose, cancellationToken);

    private async Task<Result> AcquireAsync(
        string kind,
        IEnumerable<Guid> ids,
        LockPurpose purpose,
        CancellationToken cancellationToken)
    {
        if (dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Catalog locks are transaction-scoped. Run the command as an ITransactionalCommand.");
        }

        var timeout = purpose == LockPurpose.Synchronization
            ? options.Value.SynchronizationTimeoutMilliseconds
            : options.Value.AdminCommandTimeoutMilliseconds;

        // A stable acquisition order prevents deadlocks between callers locking several entries of one kind.
        foreach (var id in ids.Distinct().Order())
        {
            var returnCode = new SqlParameter("@ReturnCode", SqlDbType.Int) { Direction = ParameterDirection.Output };

            await dbContext.Database.ExecuteSqlRawAsync(
                AcquireSql,
                [
                    returnCode,
                    new SqlParameter("@Resource", SqlDbType.NVarChar, 255) { Value = $"fixtures:{kind}:{id:N}" },
                    new SqlParameter("@LockTimeout", SqlDbType.Int) { Value = timeout }
                ],
                cancellationToken);

            // 0 = granted immediately, 1 = granted after waiting; negative values are timeout, cancel or deadlock.
            if ((int)returnCode.Value < 0)
                return Result.Failure(Errors.Locking.ResourceBusy);
        }

        return Result.Success();
    }
}
