// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Quartz;
using Sporeo.Fixtures.Application.Catalogs.Refresh;
using Sporeo.Fixtures.Worker.Observability;

namespace Sporeo.Fixtures.Worker.Jobs.Catalogs;

/// <summary>
/// Quartz job that loads the sports and leagues catalog of the external provider into the cache read by the API.
/// </summary>
/// <remarks>
/// Fired by its cron trigger, on worker start (<see cref="CatalogWarmupService"/>) and on an administrator request
/// (<see cref="Messaging.Catalogs.CatalogRefreshRequestedConsumer"/>); the firing passes its
/// <see cref="CatalogRefreshMode"/> in <see cref="ModeKey"/>, and the cron trigger passes none.
/// One firing at a time across the cluster, so repeated requests never call the provider in parallel.
/// </remarks>
[DisallowConcurrentExecution]
internal sealed class CatalogRefreshJob(
    ICatalogRefresher catalogRefresher,
    ILogger<CatalogRefreshJob> logger) : IJob
{
    /// <summary>
    /// The key of the job.
    /// </summary>
    public static readonly JobKey Key = new(nameof(CatalogRefreshJob), "CatalogJobs");

    /// <summary>
    /// The job data key of the <see cref="CatalogRefreshMode"/>, stored as its name.
    /// </summary>
    public const string ModeKey = "Mode";

    /// <summary>
    /// Builds the job data of a firing in the given mode.
    /// </summary>
    public static JobDataMap DataFor(CatalogRefreshMode mode) => new() { [ModeKey] = mode.ToString() };

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default)
    {
        var mode = context.MergedJobDataMap.TryGetString(ModeKey, out var value)
                   && Enum.TryParse<CatalogRefreshMode>(value, out var parsed)
            ? parsed
            : CatalogRefreshMode.Scheduled;

        var result = await catalogRefresher.RefreshAsync(mode, cancellationToken);
        var modeTag = new KeyValuePair<string, object?>(FixturesWorkerMetrics.CatalogRefreshModeTag, mode.ToString());

        if (result.IsFailure)
        {
            FixturesWorkerMetrics.CatalogRefreshesFailed.Add(1, modeTag);
            logger.LogWarning(
                "Catalog refresh ({Mode}) failed; the cached catalog is kept: {ErrorCode} {ErrorMessage}",
                mode,
                result.Error.Code,
                result.Error.Message);
            throw new JobExecutionException($"CatalogRefreshJob ({mode}) failed: {result.Error.Code}");
        }

        if (result.Value == CatalogRefreshOutcome.Skipped)
        {
            FixturesWorkerMetrics.CatalogRefreshesSkipped.Add(1, modeTag);
            logger.LogInformation("Catalog refresh ({Mode}) skipped.", mode);
            return;
        }

        FixturesWorkerMetrics.CatalogRefreshesCompleted.Add(1, modeTag);
        logger.LogInformation("Catalog refresh ({Mode}) finished.", mode);
    }
}
