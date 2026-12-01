// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Diagnostics.Metrics;

namespace Sporeo.Fixtures.Worker.Observability;

/// <summary>
/// OpenTelemetry metrics for fixture synchronization.
/// </summary>
public static class FixturesWorkerMetrics
{
    /// <summary>
    /// Meter name used by the fixtures worker.
    /// </summary>
    public const string MeterName = "Sporeo.Fixtures.Worker";

    private static readonly Meter Meter = new(MeterName);

    /// <summary>
    /// Counts completed sync job firings.
    /// </summary>
    public static readonly Counter<long> SyncJobsCompleted =
        Meter.CreateCounter<long>("fixtures.sync.jobs.completed");

    /// <summary>
    /// Counts failed sync job firings.
    /// </summary>
    public static readonly Counter<long> SyncJobsFailed =
        Meter.CreateCounter<long>("fixtures.sync.jobs.failed");

    /// <summary>
    /// Counts fixtures fetched from external providers.
    /// </summary>
    public static readonly Counter<long> FixturesFetched =
        Meter.CreateCounter<long>("fixtures.sync.fixtures.fetched");

    /// <summary>
    /// The tag of the catalog refresh counters naming the <c>CatalogRefreshMode</c> of the firing.
    /// </summary>
    public const string CatalogRefreshModeTag = "mode";

    /// <summary>
    /// Counts catalog refreshes that fetched and cached the provider catalog.
    /// </summary>
    public static readonly Counter<long> CatalogRefreshesCompleted =
        Meter.CreateCounter<long>("fixtures.catalog.refreshes.completed");

    /// <summary>
    /// Counts catalog refreshes skipped without calling the provider: the catalog was already cached, or a manual
    /// request came within the cooldown.
    /// </summary>
    public static readonly Counter<long> CatalogRefreshesSkipped =
        Meter.CreateCounter<long>("fixtures.catalog.refreshes.skipped");

    /// <summary>
    /// Counts catalog refreshes that failed; the cached catalog is kept.
    /// </summary>
    public static readonly Counter<long> CatalogRefreshesFailed =
        Meter.CreateCounter<long>("fixtures.catalog.refreshes.failed");
}
