// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Quartz;

namespace Sporeo.E2E.Tests.Clients;

/// <summary>
/// Fires the jobs of the worker in place of their cron triggers, which the environment switches off.
/// </summary>
/// <remarks>
/// A Quartz scheduler of its own on the job store of the worker (quartz-db), without threads and never started: it
/// only adds a one-off trigger to the store, and the worker, a node of the same cluster, runs the job as if its cron
/// trigger had fired. The job keys are the ones the worker registers (Sporeo.Fixtures.Worker DependencyInjection).
/// </remarks>
public sealed class WorkerJobs : IAsyncDisposable
{
    private static readonly JobKey CatalogRefresh = new("CatalogRefreshJob", "CatalogJobs");
    private static readonly JobKey ShortTermSyncDispatcher = new("SyncDispatcherJob", "SyncJobs");
    private static readonly JobKey LongTermSync = new("LongTermSyncJob", "SyncJobs");

    private readonly ServiceProvider _services;
    private readonly IScheduler _scheduler;

    private WorkerJobs(ServiceProvider services, IScheduler scheduler)
    {
        _services = services;
        _scheduler = scheduler;
    }

    /// <summary>
    /// Connects to the job store once the worker has registered its jobs there.
    /// </summary>
    public static async Task<WorkerJobs> ConnectAsync(string connectionString, CancellationToken cancellationToken)
    {
        var schedulerName = await WaitForSchedulerNameAsync(connectionString, cancellationToken);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddQuartz(quartz =>
        {
            // The scheduler of the worker owns the jobs by its name; the id only has to differ from its nodes.
            quartz.ConfigureScheduler(options =>
            {
                options.InstanceName = schedulerName;
                options.InstanceId = "e2e-tests";
            });
            quartz.UseThreadPool<Quartz.Impl.ZeroSizeThreadPool>();
            quartz.UsePersistentStore(store =>
            {
                store.UsePostgres(connectionString);
                store.UseSystemTextJsonSerializer();
                store.UseClustering();
            });
        });

        var provider = services.BuildServiceProvider();
        var scheduler = await provider.GetRequiredService<ISchedulerFactory>().GetScheduler(cancellationToken);
        return new WorkerJobs(provider, scheduler);
    }

    /// <summary>The scheduled refresh of the provider catalog (UC-11).</summary>
    public Task RefreshCatalogAsync() => _scheduler.TriggerJob(CatalogRefresh).AsTask();

    /// <summary>The hourly short-term sync: one sync job for each monitored league (UC-08).</summary>
    public Task RunShortTermSyncAsync() => _scheduler.TriggerJob(ShortTermSyncDispatcher).AsTask();

    /// <summary>The nightly long-term sync of the current seasons (UC-09).</summary>
    public Task RunLongTermSyncAsync() => _scheduler.TriggerJob(LongTermSync).AsTask();

    // The worker stores its jobs when its scheduler starts, after the migrator; their rows also name its scheduler.
    private static async Task<string> WaitForSchedulerNameAsync(string connectionString, CancellationToken cancellationToken)
    {
        await using var dataSource = NpgsqlDataSource.Create(connectionString);

        while (true)
        {
            await using var command = dataSource.CreateCommand(
                "SELECT sched_name FROM qrtz_job_details WHERE job_name = @name AND job_group = @group");
            command.Parameters.AddWithValue("name", CatalogRefresh.Name);
            command.Parameters.AddWithValue("group", CatalogRefresh.Group);

            if (await command.ExecuteScalarAsync(cancellationToken) is string name)
                return name;

            await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _scheduler.Shutdown(waitForJobsToComplete: false);
        await _services.DisposeAsync();
    }
}
