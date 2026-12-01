// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Quartz;
using Sporeo.Fixtures.Application.Leagues.Data;

namespace Sporeo.Fixtures.Worker.Jobs.Fixtures;

[DisallowConcurrentExecution]
internal sealed class SyncDispatcherJob(
    ILeagueReadStore leagueReadStore,
    ILogger<SyncDispatcherJob> logger) : IJob
{
    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("SyncDispatcherJob started. Looking for monitored leagues.");
        var monitoredLeagues = await leagueReadStore.GetMonitoredLeaguesForSyncAsync(cancellationToken);

        if (monitoredLeagues.Count == 0)
        {
            logger.LogInformation("No monitored leagues found. Dispatcher finished.");
            return;
        }

        logger.LogInformation("Found {Count} monitored leagues. Dispatching ShortTerm sync jobs.", monitoredLeagues.Count);

        foreach (var league in monitoredLeagues)
        {
            var jobDataMap = new JobDataMap
            {
                { ShortTermSyncJob.LeagueIdKey, league.LeagueId.Value.ToString() }
            };

            await context.Scheduler.TriggerJob(
                ShortTermSyncJob.Key,
                jobDataMap,
                cancellationToken);
        }

        logger.LogInformation("SyncDispatcherJob successfully dispatched {Count} jobs.", monitoredLeagues.Count);
    }
}
