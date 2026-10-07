using MediatR;
using Microsoft.Extensions.Logging;
using Sporeo.BuildingBlocks.Application.Messaging.DomainEvents;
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
        var command = new EnrichVenueLocationCommand(notification.DomainEvent.VenueId);

        var result = await sender.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            logger.LogWarning(
                "Could not retry geocoding for venue {VenueId}. Reason: {Error}",
                notification.DomainEvent.VenueId,
                result.Error);
        }
    }
}
