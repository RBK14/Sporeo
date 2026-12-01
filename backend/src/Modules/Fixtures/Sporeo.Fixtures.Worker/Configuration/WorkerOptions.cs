// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Worker.Configuration;

/// <summary>
/// Quartz scheduling options for the fixtures worker.
/// </summary>
public sealed class WorkerOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Worker";

    /// <summary>
    /// Cron expression for the short-term sync dispatcher job.
    /// </summary>
    public string DispatcherCron { get; init; } = "0 30 * * * ?";

    /// <summary>
    /// Cron expression for the long-term (full season) sync job.
    /// </summary>
    public string LongTermSyncCron { get; init; } = "0 0 3 * * ?";

    /// <summary>
    /// Cron expression for the refresh of the provider catalog of sports and leagues.
    /// </summary>
    public string CatalogRefreshCron { get; init; } = "0 15 0/12 * * ?";

    /// <summary>
    /// The longest time the scheduler waits before it polls the job store again when no trigger is due. A trigger
    /// fired by another node of the cluster, e.g. a sync requested on another worker, runs at most this late.
    /// </summary>
    public TimeSpan SchedulerIdleWaitTime { get; init; } = TimeSpan.FromSeconds(30);
}
