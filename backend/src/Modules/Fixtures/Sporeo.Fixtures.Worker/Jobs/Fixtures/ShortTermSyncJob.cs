using MediatR;
using Quartz;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatch;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Worker.Observability;
using Errors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Worker.Jobs.Fixtures;

/// <summary>
/// Quartz job that fetches near-term fixtures of a single league through the provider gateway
/// and dispatches a batch save command.
/// </summary>
/// <remarks>
/// Quartz creates a DI scope per firing. This job must not store scoped dependencies in static state.
/// Concurrent execution of the same JobKey is disallowed.
/// Chunking, scope isolation, and unique-constraint retries are handled by the application command.
/// </remarks>
[DisallowConcurrentExecution]
internal sealed class ShortTermSyncJob(
    IExternalProviderGateway providerGateway,
    ISender sender,
    ILogger<ShortTermSyncJob> logger) : IJob
{
    /// <summary>Quartz key of the job, shared by the registration and the dispatcher.</summary>
    public static readonly JobKey Key = new(nameof(ShortTermSyncJob), "SyncJobs");

    /// <summary>
    /// Job data key holding the internal identifier of the league to synchronize.
    /// </summary>
    public const string LeagueIdKey = "LeagueId";

    /// <inheritdoc />
    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
        var rawLeagueId = context.MergedJobDataMap.GetString(LeagueIdKey);

        // Triggers persisted before the job data switched to internal ids carry no league id; the next dispatch replaces them.
        if (!Guid.TryParse(rawLeagueId, out var leagueGuid) || leagueGuid == Guid.Empty)
        {
            logger.LogWarning(
                "Short-Term sync skipped: the trigger has no valid league id ({RawLeagueId}).",
                rawLeagueId);
            return;
        }

        var leagueId = LeagueId.FromValue(leagueGuid);

        try
        {
            logger.LogInformation("Starting Short-Term sync for league {LeagueId}", leagueGuid);

            var fetchResult = await providerGateway.FetchShortTermFixturesAsync(leagueId, cancellationToken);

            if (fetchResult.IsFailure)
            {
                logger.LogError(
                    "Fetching fixtures of league {LeagueId} failed: {ErrorCode} {ErrorMessage}",
                    leagueGuid,
                    fetchResult.Error.Code,
                    fetchResult.Error.Message);

                throw new JobExecutionException($"Provider fetch failed: {fetchResult.Error.Code}")
                {
                    RefireImmediately = IsRetriable(fetchResult.Error)
                };
            }

            var fixtures = fetchResult.Value;
            if (fixtures.Count == 0)
            {
                logger.LogInformation(
                    "External API returned no fixtures for league {LeagueId} (empty success).",
                    leagueGuid);
                FixturesWorkerMetrics.SyncJobsCompleted.Add(1);
                return;
            }

            FixturesWorkerMetrics.FixturesFetched.Add(fixtures.Count);

            var result = await sender.Send(new SyncFixturesBatchCommand(leagueId, fixtures), cancellationToken);
            if (result.IsFailure)
            {
                logger.LogError(
                    "During sync of league {LeagueId}, an error occurred: {ErrorCode} {ErrorMessage}",
                    leagueGuid,
                    result.Error.Code,
                    result.Error.Message);

                throw new JobExecutionException($"Sync failed: {result.Error.Code}");
            }

            var report = result.Value;
            if (report.HasWarnings)
            {
                logger.LogWarning(
                    "Sync of league {LeagueId} completed with partial success. Status={Status}, Failed={Failed}, Inserted={Inserted}, Updated={Updated}, Skipped={Skipped}",
                    leagueGuid,
                    report.Status,
                    report.Failed,
                    report.Inserted,
                    report.Updated,
                    report.Skipped);
            }
            else
            {
                logger.LogInformation(
                    "Successfully synchronized {Count} fixtures for league {LeagueId}. Inserted={Inserted}, Updated={Updated}",
                    fixtures.Count,
                    leagueGuid,
                    report.Inserted,
                    report.Updated);
            }

            FixturesWorkerMetrics.SyncJobsCompleted.Add(1);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (JobExecutionException)
        {
            FixturesWorkerMetrics.SyncJobsFailed.Add(1);
            throw;
        }
        catch (Exception ex)
        {
            FixturesWorkerMetrics.SyncJobsFailed.Add(1);
            logger.LogError(ex, "Critical error during sync of league {LeagueId}", leagueGuid);
            throw new JobExecutionException(ex);
        }
    }

    // Unavailable and RateLimited are left out on purpose: an open circuit or a lasting provider block fails
    // instantly, so refiring at once would spin in a hot loop. Short 429s are waited out inside the HTTP client;
    // RateLimited here means that cooldown retries were exhausted, so the next dispatch should pick the league up.
    private static bool IsRetriable(Error error) =>
        error.Code == Errors.ExternalProvider.Transient.Code;
}
