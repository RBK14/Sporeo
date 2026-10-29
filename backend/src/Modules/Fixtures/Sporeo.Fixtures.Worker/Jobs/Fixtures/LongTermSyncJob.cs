using MediatR;
using Quartz;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatch;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Worker.Observability;
using Errors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Worker.Jobs.Fixtures;

/// <summary>
/// Quartz job that fetches full-season fixtures for monitored leagues and syncs them in batches.
/// </summary>
[DisallowConcurrentExecution]
internal sealed class LongTermSyncJob(
    ILeagueReadStore leagueReadStore,
    IExternalProviderGateway providerGateway,
    ISender sender,
    ILogger<LongTermSyncJob> logger) : IJob
{
    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default)
    {
        var targets = await leagueReadStore.GetMonitoredLeaguesWithCurrentSeasonAsync(cancellationToken);

        if (targets.Count == 0)
        {
            logger.LogInformation("No monitored leagues with an active season found. LongTermSyncJob finished.");
            return;
        }

        logger.LogInformation("Found {Count} leagues for Long-Term sync.", targets.Count);

        var hadFailures = false;

        for (var index = 0; index < targets.Count; index++)
        {
            var target = targets[index];
            var leagueId = target.LeagueId.Value;

            try
            {
                logger.LogInformation(
                    "Fetching whole season '{Season}' for league {LeagueId}.",
                    target.CurrentSeasonName,
                    leagueId);

                var fetchResult = await providerGateway.FetchLongTermFixturesAsync(
                    target.LeagueId,
                    target.CurrentSeasonName,
                    cancellationToken);

                if (fetchResult.IsFailure)
                {
                    logger.LogWarning(
                        "Failed to fetch long term fixtures for league {LeagueId}: {ErrorCode} {ErrorMessage}",
                        leagueId,
                        fetchResult.Error.Code,
                        fetchResult.Error.Message);
                    hadFailures = true;

                    // Short 429s are waited out inside the HTTP client. RateLimited here is a lasting block after
                    // those retries; remaining leagues would fail the same way, so abort the run.
                    if (fetchResult.Error.Code == Errors.ExternalProvider.RateLimited.Code)
                    {
                        var skipped = targets.Count - index - 1;
                        logger.LogWarning(
                            "Long-term sync aborted after lasting TheSportsDB rate limit on league {LeagueId}; skipped {SkippedCount} remaining leagues.",
                            leagueId,
                            skipped);
                        break;
                    }

                    continue;
                }

                if (fetchResult.Value.Count == 0)
                    continue;

                FixturesWorkerMetrics.FixturesFetched.Add(fetchResult.Value.Count);

                var syncResult = await sender.Send(
                    new SyncFixturesBatchCommand(target.LeagueId, fetchResult.Value),
                    cancellationToken);

                if (syncResult.IsFailure)
                {
                    logger.LogError(
                        "Batch sync failed for league {LeagueId}: {ErrorCode} {ErrorMessage}",
                        leagueId,
                        syncResult.Error.Code,
                        syncResult.Error.Message);
                    hadFailures = true;
                    continue;
                }

                if (syncResult.Value.HasWarnings)
                {
                    logger.LogWarning(
                        "Long-term sync of league {LeagueId} completed with partial success. Failed={Failed}, Skipped={Skipped}",
                        leagueId,
                        syncResult.Value.Failed,
                        syncResult.Value.Skipped);
                }

                if (syncResult.Value.HasFailures)
                    hadFailures = true;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                hadFailures = true;
                logger.LogError(
                    ex,
                    "Unhandled error during long-term sync of league {LeagueId}",
                    leagueId);
            }
        }

        if (hadFailures)
        {
            FixturesWorkerMetrics.SyncJobsFailed.Add(1);
            throw new JobExecutionException("LongTermSyncJob completed with one or more league failures.");
        }

        FixturesWorkerMetrics.SyncJobsCompleted.Add(1);
        logger.LogInformation("LongTermSyncJob successfully finished processing {Count} leagues.", targets.Count);
    }
}
