using MediatR;
using Quartz;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatch;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Worker.Observability;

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

        foreach (var target in targets)
        {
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
