// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Quartz;
using Sporeo.Fixtures.Application.Catalogs.Refresh;

namespace Sporeo.Fixtures.Worker.Jobs.Catalogs;

/// <summary>
/// Fires <see cref="CatalogRefreshJob"/> once on start in <see cref="CatalogRefreshMode.IfEmpty"/>, so the admin
/// catalog is available without waiting for the next cron firing.
/// </summary>
/// <remarks>
/// The trigger goes to the persistent store and fires once the scheduler starts. With several workers each fires one,
/// and the job runs them one at a time: the first fills the cache, the others find it filled and skip.
/// A failure is only logged; the cron trigger loads the catalog later.
/// </remarks>
internal sealed class CatalogWarmupService(
    ISchedulerFactory schedulerFactory,
    ILogger<CatalogWarmupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            var scheduler = await schedulerFactory.GetScheduler(stoppingToken);
            await scheduler.TriggerJob(
                CatalogRefreshJob.Key,
                CatalogRefreshJob.DataFor(CatalogRefreshMode.IfEmpty),
                stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not schedule the catalog refresh on start.");
        }
    }
}
