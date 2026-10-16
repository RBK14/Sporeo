using MediatR;
using Microsoft.Extensions.Logging;
using Sporeo.BuildingBlocks.Application.Messaging.DomainEvents;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatch;
using Sporeo.Fixtures.Domain.Leagues.Events;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;
using Errors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Application.Leagues.EventHandlers;

/// <summary>
/// Runs the initial near-term synchronization of a league as soon as its monitoring is enabled.
/// Throws on failure so the outbox retries the event.
/// </summary>
internal sealed class LeagueMonitoringEnabledDomainEventHandler(
    IExternalProviderGateway providerGateway,
    ISender sender,
    ILogger<LeagueMonitoringEnabledDomainEventHandler> logger)
    : INotificationHandler<DomainEventNotification<LeagueMonitoringEnabledDomainEvent>>
{
    public async Task Handle(DomainEventNotification<LeagueMonitoringEnabledDomainEvent> notification, CancellationToken cancellationToken)
    {
        var leagueId = notification.DomainEvent.LeagueId;

        var fixturesResult = await providerGateway.FetchShortTermFixturesAsync(leagueId, cancellationToken);

        if (fixturesResult.IsFailure &&
            (fixturesResult.Error.Code == DomainErrors.League.NotFoundCode ||
             fixturesResult.Error.Code == DomainErrors.League.NotLinkedToProvider.Code))
        {
            // Nothing to retry: the league was deleted meanwhile or has no provider to sync from.
            logger.LogWarning(
                "Initial sync of league {LeagueId} skipped: {ErrorCode}",
                leagueId.Value,
                fixturesResult.Error.Code);
            return;
        }

        if (fixturesResult.IsFailure)
        {
            logger.LogWarning(
                "Could not fetch initial fixtures for league {LeagueId}. Reason: {Error}",
                leagueId.Value,
                fixturesResult.Error);

            var message = $"Initial sync fetch failed: {fixturesResult.Error.Code}";

            // These failures concern the whole provider, so the outbox stops the batch instead of failing every league.
            if (IsProviderUnavailable(fixturesResult.Error))
                throw new DependencyUnavailableException("External provider", message);

            throw new InvalidOperationException(message);
        }

        if (fixturesResult.Value.Count == 0)
            return;

        var batchResult = await sender.Send(
            new SyncFixturesBatchCommand(leagueId, fixturesResult.Value),
            cancellationToken);

        if (batchResult.IsFailure)
        {
            logger.LogWarning(
                "Could not process initial sync batch for league {LeagueId}. Reason: {Error}",
                leagueId.Value,
                batchResult.Error);

            throw new InvalidOperationException($"Initial batch sync failed: {batchResult.Error.Code}");
        }

        if (batchResult.Value.HasWarnings)
        {
            logger.LogWarning(
                "Initial sync batch for league {LeagueId} completed with partial success. Status={Status}, Failed={Failed}, Skipped={Skipped}",
                leagueId.Value,
                batchResult.Value.Status,
                batchResult.Value.Failed,
                batchResult.Value.Skipped);
        }

        if (batchResult.Value.HasFailures)
        {
            throw new InvalidOperationException(
                $"Initial batch sync completed with failures: Failed={batchResult.Value.Failed}, Skipped={batchResult.Value.Skipped}");
        }
    }

    private static bool IsProviderUnavailable(Error error) =>
        error.Code == Errors.ExternalProvider.Unavailable.Code
        || error.Code == Errors.ExternalProvider.Transient.Code
        || error.Code == Errors.ExternalProvider.RateLimited.Code;
}
