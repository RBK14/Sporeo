using MediatR;
using Microsoft.Extensions.Logging;
using Sporeo.BuildingBlocks.Application.Messaging.DomainEvents;
using Sporeo.BuildingBlocks.Application.Messaging.EventBus;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Venues.Events;
using Sporeo.Location.Messaging.Contracts.Commands;

namespace Sporeo.Fixtures.Application.Venues.EventHandlers;

/// <summary>
/// Handles an administrator's request to geocode a venue again by asking the Location service to geocode it.
/// </summary>
/// <remarks>
/// The command carries the domain event identifier as its message identifier, so a command sent again by an outbox
/// retry is recognized as a duplicate by the Location service, while every new request from an administrator is not.
/// A failure to send propagates, so the outbox retries.
/// </remarks>
internal sealed class VenueGeocodingRequestedDomainEventHandler(
    IVenueRepository venueRepository,
    IEventBus eventBus,
    ILogger<VenueGeocodingRequestedDomainEventHandler> logger)
    : INotificationHandler<DomainEventNotification<VenueGeocodingRequestedDomainEvent>>
{
    public async Task Handle(
        DomainEventNotification<VenueGeocodingRequestedDomainEvent> notification,
        CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;

        var input = await venueRepository.GetGeocodingInputAsync(domainEvent.VenueId, cancellationToken);
        if (input is null)
        {
            logger.LogWarning("Venue {VenueId} no longer exists; the geocoding retry is dropped.", domainEvent.VenueId);
            return;
        }

        // Coordinates stored since the retry was requested make it unnecessary.
        if (input.HasCoordinates)
            return;

        // A retry must reach the provider even when an earlier lookup of the same address was cached as not found.
        var command = new GeocodeVenueIntegrationCommand(
            domainEvent.VenueId.Value,
            input.Name,
            input.Street,
            input.City,
            input.Country,
            IgnoreCachedMiss: true);

        await eventBus.SendAsync(command, domainEvent.EventId, cancellationToken);
    }
}
