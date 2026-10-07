using MediatR;
using Microsoft.Extensions.Logging;
using Sporeo.BuildingBlocks.Application.Messaging.DomainEvents;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Venues.Commands.EnrichVenueLocation;
using Sporeo.Fixtures.Domain.Venues.Events;

namespace Sporeo.Fixtures.Application.Venues.EventHandlers;

/// <summary>
/// Handles an administrator's request to geocode a venue again by running the enrichment process.
/// </summary>
internal sealed class VenueGeocodingRequestedDomainEventHandler(
    ISender sender,
    ILogger<VenueGeocodingRequestedDomainEventHandler> logger)
    : INotificationHandler<DomainEventNotification<VenueGeocodingRequestedDomainEvent>>
{
    public async Task Handle(
        DomainEventNotification<VenueGeocodingRequestedDomainEvent> notification,
        CancellationToken cancellationToken)
    {
        // A retry must reach the provider even when an earlier lookup of the same address was cached as not found.
        var command = new EnrichVenueLocationCommand(notification.DomainEvent.VenueId, IgnoreCachedMiss: true);

        var result = await sender.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            // A busy venue is transient: throwing lets the outbox retry instead of discarding the geocoding result.
            if (result.Error == Errors.Locking.ResourceBusy)
                throw new InvalidOperationException($"Venue geocoding retry deferred: {result.Error.Code}");

            logger.LogWarning(
                "Could not retry geocoding for venue {VenueId}. Reason: {Error}",
                notification.DomainEvent.VenueId,
                result.Error);
        }
    }
}
