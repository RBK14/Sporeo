using System.Data;
using System.Globalization;
using System.Text;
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
    // Keeps one batch far below SQL Server's limit of 2 100 parameters per request.
    private const int MaxLocksPerBatch = 500;

    private const string AcquireStatement =
        "EXEC @ReturnCode = sp_getapplock @Resource = {0}, @LockMode = 'Exclusive', " +
        "@LockOwner = 'Transaction', @LockTimeout = @LockTimeout;\n" +
        "IF @ReturnCode < 0 RETURN;\n";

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
        var resources = ids.Distinct().Order().Select(id => $"fixtures:{kind}:{id:N}").ToList();

        foreach (var batch in resources.Chunk(MaxLocksPerBatch))
        {
            var returnCode = new SqlParameter("@ReturnCode", SqlDbType.Int) { Direction = ParameterDirection.Output };
            var parameters = new List<SqlParameter>
            {
                returnCode,
                new("@LockTimeout", SqlDbType.Int) { Value = timeout }
            };

            // One round trip per batch: the locks are taken in order and the batch stops at the first failure.
            var sql = new StringBuilder("SET @ReturnCode = 0;\n");
            for (var index = 0; index < batch.Length; index++)
            {
                var name = $"@Resource{index}";
                parameters.Add(new SqlParameter(name, SqlDbType.NVarChar, 255) { Value = batch[index] });
                sql.AppendFormat(CultureInfo.InvariantCulture, AcquireStatement, name);
            }

            await dbContext.Database.ExecuteSqlRawAsync(sql.ToString(), parameters, cancellationToken);

            // 0 = granted immediately, 1 = granted after waiting; negative values are timeout, cancel or deadlock.
            if ((int)returnCode.Value < 0)
                return Result.Failure(Errors.Locking.ResourceBusy);
        }

        return Result.Success();
    }
}
