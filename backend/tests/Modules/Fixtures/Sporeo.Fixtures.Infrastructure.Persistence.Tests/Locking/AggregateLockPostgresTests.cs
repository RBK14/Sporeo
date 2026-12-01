// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;
using AppErrors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

/// <summary>
/// Behaviour of the PostgreSQL advisory-lock based aggregate lock: what a caller can rely on after a busy lock,
/// a timeout or a cancellation, and that lock order prevents deadlocks.
/// </summary>
[Collection(FixturesPostgresCollection.Name)]
public sealed class AggregateLockPostgresTests
{
    private const string DatabaseName = "sporeo_fixtures_aggregate_lock_tests";
    private const string Kind = "league";
    private const int NonDefaultStatementTimeout = 123_456;

    [Fact]
    public async Task AfterResourceBusy_TheSameTransaction_ShouldStillQuerySaveAndCommit()
    {
        var databaseName = $"{DatabaseName}_busy_usable";
        await using var provider = await CreateProviderAsync(databaseName);
        var leagueId = Guid.NewGuid();
        var sport = Sport.Create("Tennis").Value;

        await using (var holder = await AdvisoryLockHolder.StartAsync(databaseName, Kind, leagueId))
        {
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var aggregateLock = scope.ServiceProvider.GetRequiredService<IAggregateLock>();

            var result = await db.ExecuteInTransactionAsync(
                async ct =>
                {
                    var busy = await aggregateLock.AcquireLeaguesAsync([LeagueId.FromValue(leagueId)], LockPurpose.AdminCommand, ct);

                    // PostgreSQL aborts a transaction on any error; the savepoint of the lock keeps this one alive.
                    var sportsBefore = await db.Sports.CountAsync(ct);
                    db.Sports.Add(sport);
                    await db.SaveChangesAsync(ct);
                    (await db.Sports.CountAsync(ct)).Should().Be(sportsBefore + 1);

                    return busy;
                },
                _ => true);

            result.Error.Should().Be(AppErrors.Locking.ResourceBusy);
        }

        await using var verifyScope = provider.CreateAsyncScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<FixturesDbContext>();
        (await verifyDb.Sports.AnyAsync(s => s.Id == sport.Id)).Should().BeTrue();
    }

    [Fact]
    public async Task StatementTimeout_ShouldBeRestored_AfterSuccessAndAfterTimeout()
    {
        var databaseName = $"{DatabaseName}_statement_timeout";
        await using var provider = await CreateProviderAsync(
            databaseName,
            connectionStringOptions: $";Options=-c statement_timeout={NonDefaultStatementTimeout}");
        var freeLeague = Guid.NewGuid();
        var heldLeague = Guid.NewGuid();

        await using var holder = await AdvisoryLockHolder.StartAsync(databaseName, Kind, heldLeague);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
        var aggregateLock = scope.ServiceProvider.GetRequiredService<IAggregateLock>();

        var timeouts = await db.ExecuteInTransactionAsync(
            async ct =>
            {
                var initial = await ReadStatementTimeoutAsync(db, ct);

                var success = await aggregateLock.AcquireLeaguesAsync([LeagueId.FromValue(freeLeague)], LockPurpose.AdminCommand, ct);
                var afterSuccess = await ReadStatementTimeoutAsync(db, ct);

                var busy = await aggregateLock.AcquireLeaguesAsync([LeagueId.FromValue(heldLeague)], LockPurpose.AdminCommand, ct);
                var afterTimeout = await ReadStatementTimeoutAsync(db, ct);

                success.IsSuccess.Should().BeTrue();
                busy.Error.Should().Be(AppErrors.Locking.ResourceBusy);
                return (initial, afterSuccess, afterTimeout);
            },
            _ => false);

        timeouts.initial.Should().Be(NonDefaultStatementTimeout);
        timeouts.afterSuccess.Should().Be(NonDefaultStatementTimeout);
        timeouts.afterTimeout.Should().Be(NonDefaultStatementTimeout);
    }

    [Fact]
    public async Task LocksTakenBeforeATimeout_ShouldBeReleased()
    {
        var databaseName = $"{DatabaseName}_released";
        await using var provider = await CreateProviderAsync(databaseName);
        var (lowest, middle, highest) = await CreateSortedIdsAsync(databaseName);

        await using var holder = await AdvisoryLockHolder.StartAsync(databaseName, Kind, highest);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
        var aggregateLock = scope.ServiceProvider.GetRequiredService<IAggregateLock>();

        // The transaction stays open, so only the rollback to the savepoint can free the locks taken before the timeout.
        var result = await db.ExecuteInTransactionAsync(
            async ct =>
            {
                var busy = await aggregateLock.AcquireLeaguesAsync(
                    [LeagueId.FromValue(lowest), LeagueId.FromValue(middle), LeagueId.FromValue(highest)],
                    LockPurpose.AdminCommand,
                    ct);

                (await AdvisoryLockHolder.IsFreeAsync(databaseName, Kind, lowest)).Should().BeTrue();
                (await AdvisoryLockHolder.IsFreeAsync(databaseName, Kind, middle)).Should().BeTrue();
                return busy;
            },
            _ => false);

        result.Error.Should().Be(AppErrors.Locking.ResourceBusy);
    }

    [Fact]
    public async Task Locks_ShouldBeTakenInKeyOrder_SoWaitingForTheMiddleOneHoldsOnlyTheLowestOne()
    {
        var databaseName = $"{DatabaseName}_order";
        await using var provider = await CreateProviderAsync(databaseName, budgetMilliseconds: 10_000);
        var (lowest, middle, highest) = await CreateSortedIdsAsync(databaseName);

        var holder = await AdvisoryLockHolder.StartAsync(databaseName, Kind, middle);
        try
        {
            // Passed in an order that differs from the key order on purpose.
            var caller = Task.Run(async () =>
            {
                await using var scope = provider.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
                var aggregateLock = scope.ServiceProvider.GetRequiredService<IAggregateLock>();

                return await db.ExecuteInTransactionAsync(
                    ct => aggregateLock.AcquireLeaguesAsync(
                        [LeagueId.FromValue(highest), LeagueId.FromValue(lowest), LeagueId.FromValue(middle)],
                        LockPurpose.AdminCommand,
                        ct),
                    _ => false);
            });

            await WaitUntilAsync(async () => !await AdvisoryLockHolder.IsFreeAsync(databaseName, Kind, lowest));

            caller.IsCompleted.Should().BeFalse("the caller waits for the middle key");
            (await AdvisoryLockHolder.IsFreeAsync(databaseName, Kind, highest)).Should().BeTrue();

            await holder.DisposeAsync();

            (await caller).IsSuccess.Should().BeTrue();
        }
        finally
        {
            await holder.DisposeAsync();
        }
    }

    [Fact]
    public async Task Cancellation_ShouldThrowOperationCanceled_NotReturnResourceBusy()
    {
        var databaseName = $"{DatabaseName}_cancel";
        await using var provider = await CreateProviderAsync(databaseName, budgetMilliseconds: 10_000);
        var leagueId = Guid.NewGuid();

        await using var holder = await AdvisoryLockHolder.StartAsync(databaseName, Kind, leagueId);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
        var aggregateLock = scope.ServiceProvider.GetRequiredService<IAggregateLock>();
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));

        var act = () => db.ExecuteInTransactionAsync(
            ct => aggregateLock.AcquireLeaguesAsync([LeagueId.FromValue(leagueId)], LockPurpose.AdminCommand, ct),
            _ => false,
            cancellation.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task WithoutTransaction_ShouldThrowInvalidOperation()
    {
        await using var provider = await CreateProviderAsync($"{DatabaseName}_no_transaction");
        await using var scope = provider.CreateAsyncScope();
        var aggregateLock = scope.ServiceProvider.GetRequiredService<IAggregateLock>();

        var act = () => aggregateLock.AcquireLeaguesAsync([LeagueId.New()], LockPurpose.AdminCommand);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task EmptyIdList_ShouldSucceedWithoutLocking()
    {
        await using var provider = await CreateProviderAsync($"{DatabaseName}_empty");
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
        var aggregateLock = scope.ServiceProvider.GetRequiredService<IAggregateLock>();

        var result = await db.ExecuteInTransactionAsync(
            ct => aggregateLock.AcquireLeaguesAsync([], LockPurpose.AdminCommand, ct),
            _ => false);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task OverlappingSetsInOppositeOrder_ShouldNotDeadlock()
    {
        await using var provider = await CreateProviderAsync($"{DatabaseName}_deadlock", budgetMilliseconds: 20_000);
        Guid[] ids = [Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()];

        async Task<bool> AcquireAsync(IEnumerable<Guid> order)
        {
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var aggregateLock = scope.ServiceProvider.GetRequiredService<IAggregateLock>();
            var leagueIds = order.Select(LeagueId.FromValue).ToArray();

            var result = await db.ExecuteInTransactionAsync(
                async ct =>
                {
                    var acquired = await aggregateLock.AcquireLeaguesAsync(leagueIds, LockPurpose.AdminCommand, ct);

                    // Holds the locks for a moment, so the other caller really has to wait for them.
                    await Task.Delay(20, ct);
                    return acquired;
                },
                _ => false);

            return result.IsSuccess;
        }

        for (var round = 0; round < 10; round++)
        {
            var outcomes = await Task.WhenAll(
                Task.Run(() => AcquireAsync(ids)),
                Task.Run(() => AcquireAsync(ids.Reverse())));

            outcomes.Should().AllBeEquivalentTo(true, $"round {round} must finish without a deadlock");
        }
    }

    private static Task<ServiceProvider> CreateProviderAsync(
        string databaseName,
        int budgetMilliseconds = 500,
        string? connectionStringOptions = null) =>
        FixturesPostgresTestDatabase.CreateInitializedProviderAsync(
            databaseName,
            new Dictionary<string, string?>
            {
                ["AggregateLock:AdminCommandTimeoutMilliseconds"] = budgetMilliseconds.ToString(),
                ["AggregateLock:SynchronizationTimeoutMilliseconds"] = budgetMilliseconds.ToString()
            },
            connectionStringOptions);

    private static async Task<(Guid Lowest, Guid Middle, Guid Highest)> CreateSortedIdsAsync(string databaseName)
    {
        var sorted = await AdvisoryLockHolder.OrderByLockKeyAsync(
            databaseName, Kind, [Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()]);
        return (sorted[0], sorted[1], sorted[2]);
    }

    private static Task<int> ReadStatementTimeoutAsync(FixturesDbContext db, CancellationToken cancellationToken) =>
        db.Database
            .SqlQueryRaw<int>("SELECT setting::int AS \"Value\" FROM pg_settings WHERE name = 'statement_timeout'")
            .SingleAsync(cancellationToken);

    private static async Task WaitUntilAsync(Func<Task<bool>> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (!await condition())
        {
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException("The condition did not become true in time.");

            await Task.Delay(25);
        }
    }
}
