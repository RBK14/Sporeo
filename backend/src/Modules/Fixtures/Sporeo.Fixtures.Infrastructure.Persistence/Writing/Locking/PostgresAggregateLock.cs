// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using Npgsql;
using NpgsqlTypes;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Writing.Locking;

/// <summary>
/// Aggregate lock backed by PostgreSQL transaction-scoped advisory locks, released when the current transaction ends.
/// </summary>
/// <remarks>
/// <para>
/// The lock key of an aggregate is <c>hashtextextended('fixtures:{kind}:{id:N}', 0)</c>, a 64-bit hash of the resource
/// name. Two names that happen to share a key only serialize two unrelated aggregates; correctness never depends on the
/// keys being unique, because every writer of an aggregate takes the lock of that aggregate.
/// </para>
/// <para>
/// All locks of one acquisition are taken by a single statement, so <c>statement_timeout</c> bounds the total wait,
/// not each lock separately. The statement runs inside a savepoint: PostgreSQL aborts the whole transaction on any
/// error, and rolling back to the savepoint after the timeout leaves the transaction usable, for example for the
/// inbox and outbox rows that the MassTransit consumer outbox still saves after a failed command.
/// </para>
/// </remarks>
internal sealed class PostgresAggregateLock(
    FixturesDbContext dbContext,
    IOptions<AggregateLockOptions> options)
    : IAggregateLock
{
    // The SQL command must outlive the lock budget, so a busy lock ends as ResourceBusy through statement_timeout and
    // never as a client-side command timeout, which Npgsql reports as transient and the execution strategy would retry.
    private const int CommandTimeoutMarginSeconds = 10;

    // The budget is set transaction-locally inside the savepoint, so rolling back to the savepoint also restores the
    // setting. The replaced value is read by its own statement before the budget is set, so the result does not depend
    // on the evaluation order of a select list; the success path restores it for the rest of the transaction.
    private const string BeginSql =
        "SAVEPOINT fixtures_aggregate_lock;\n" +
        "SELECT current_setting('statement_timeout');\n" +
        "SELECT set_config('statement_timeout', @budget, true);";

    // Sorting by the key itself (not by the name) gives every caller the same order even when two names share a key,
    // which prevents deadlocks. PostgreSQL evaluates a volatile function of the select list after the ORDER BY sort
    // (since 9.6), so the locks are taken in that order and the statement stops at the first lock it cannot get.
    private const string AcquireSql =
        "SELECT pg_advisory_xact_lock(lock_key) " +
        "FROM (SELECT DISTINCT hashtextextended(resource, 0) AS lock_key FROM unnest(@resources) AS resource) AS keys " +
        "ORDER BY lock_key;";

    // Releasing keeps the locks, now owned by the transaction, but would also keep the budget as statement_timeout.
    private const string CompleteSql =
        "RELEASE SAVEPOINT fixtures_aggregate_lock;\n" +
        "SELECT set_config('statement_timeout', @previous, true);";

    // Undoes the aborted statement, the locks taken before the timeout and the changed statement_timeout.
    private const string AbandonSql =
        "ROLLBACK TO SAVEPOINT fixtures_aggregate_lock;\n" +
        "RELEASE SAVEPOINT fixtures_aggregate_lock;";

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
                "Aggregate locks are transaction-scoped. Run the command as an ITransactionalCommand.");
        }

        // The order is decided by the lock statement, which sorts by the lock key.
        var resources = ids.Distinct().Select(id => AggregateLockResource.Name(kind, id)).ToArray();
        if (resources.Length == 0)
            return Result.Success();

        var budgetMilliseconds = purpose == LockPurpose.Synchronization
            ? options.Value.SynchronizationTimeoutMilliseconds
            : options.Value.AdminCommandTimeoutMilliseconds;

        var previousTimeout = await BeginAsync(budgetMilliseconds, cancellationToken);

        if (!await TryAcquireAsync(resources, budgetMilliseconds, cancellationToken))
        {
            await dbContext.Database.ExecuteSqlRawAsync(AbandonSql, cancellationToken);
            return Result.Failure(Errors.Locking.ResourceBusy);
        }

        var previous = new NpgsqlParameter("previous", NpgsqlDbType.Text) { Value = previousTimeout };
        await dbContext.Database.ExecuteSqlRawAsync(CompleteSql, [previous], cancellationToken);
        return Result.Success();
    }

    // Opens the savepoint and sets the budget in one round trip, returning the statement_timeout it replaced.
    private async Task<string> BeginAsync(int budgetMilliseconds, CancellationToken cancellationToken)
    {
        await using var command = dbContext.Database.GetDbConnection().CreateCommand();
        command.Transaction = dbContext.Database.CurrentTransaction!.GetDbTransaction();
        command.CommandText = BeginSql;
        command.Parameters.Add(new NpgsqlParameter("budget", NpgsqlDbType.Text)
        {
            Value = budgetMilliseconds.ToString(CultureInfo.InvariantCulture)
        });

        return (string)(await command.ExecuteScalarAsync(cancellationToken))!;
    }

    private async Task<bool> TryAcquireAsync(
        string[] resources,
        int budgetMilliseconds,
        CancellationToken cancellationToken)
    {
        var parameter = new NpgsqlParameter("resources", NpgsqlDbType.Array | NpgsqlDbType.Text) { Value = resources };

        var previousCommandTimeout = dbContext.Database.GetCommandTimeout();
        var budgetSeconds = (int)Math.Ceiling(budgetMilliseconds / 1000d);
        dbContext.Database.SetCommandTimeout(budgetSeconds + CommandTimeoutMarginSeconds);

        try
        {
            await dbContext.Database.ExecuteSqlRawAsync(AcquireSql, [parameter], cancellationToken);
            return true;
        }
        catch (PostgresException exception) when (
            exception.SqlState == PostgresErrorCodes.QueryCanceled &&
            !cancellationToken.IsCancellationRequested)
        {
            // 57014 is raised both by statement_timeout and by a cancel request. A cancel through the token surfaces
            // from Npgsql as OperationCanceledException and is not caught here, so this one is the exhausted budget.
            // Npgsql does not treat 57014 as transient, so the execution strategy never retries the command for it.
            return false;
        }
        finally
        {
            // Later queries of the same scope keep their normal timeout.
            dbContext.Database.SetCommandTimeout(previousCommandTimeout);
        }
    }
}
