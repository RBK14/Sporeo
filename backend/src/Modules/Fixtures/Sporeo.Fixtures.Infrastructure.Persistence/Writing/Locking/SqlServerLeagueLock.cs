using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Writing.Locking;

/// <summary>
/// League lock backed by SQL Server application locks owned by the current transaction.
/// </summary>
internal sealed class SqlServerLeagueLock(
    FixturesDbContext dbContext,
    IOptions<LeagueLockOptions> options)
    : ILeagueLock
{
    private const string AcquireSql =
        "EXEC @ReturnCode = sp_getapplock @Resource = @Resource, @LockMode = 'Exclusive', " +
        "@LockOwner = 'Transaction', @LockTimeout = @LockTimeout;";

    public async Task<Result> AcquireAsync(IEnumerable<LeagueId> leagueIds, CancellationToken cancellationToken = default)
    {
        if (dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "League locks are transaction-scoped. Run the command as an ITransactionalCommand.");
        }

        // A stable acquisition order prevents deadlocks between callers locking several leagues.
        foreach (var leagueId in leagueIds.Select(id => id.Value).Distinct().Order())
        {
            var returnCode = new SqlParameter("@ReturnCode", SqlDbType.Int) { Direction = ParameterDirection.Output };

            await dbContext.Database.ExecuteSqlRawAsync(
                AcquireSql,
                [
                    returnCode,
                    new SqlParameter("@Resource", SqlDbType.NVarChar, 255) { Value = $"fixtures:league:{leagueId:N}" },
                    new SqlParameter("@LockTimeout", SqlDbType.Int) { Value = options.Value.TimeoutMilliseconds }
                ],
                cancellationToken);

            // 0 = granted immediately, 1 = granted after waiting; negative values are timeout, cancel or deadlock.
            if ((int)returnCode.Value < 0)
                return Result.Failure(Errors.Locking.LeagueBusy);
        }

        return Result.Success();
    }
}
