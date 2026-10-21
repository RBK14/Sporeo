using MediatR;
using Microsoft.Extensions.Logging;
using Sporeo.BuildingBlocks.Application.Messaging.DomainEvents;
using Sporeo.BuildingBlocks.Application.Messaging;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Venues.Events;
using Sporeo.Location.Messaging.Contracts.Commands;

namespace Sporeo.Fixtures.Application.Venues.EventHandlers;

/// <summary>
/// Handles the notification when a venue is created by asking the Location service to geocode it.
/// </summary>
/// <remarks>
/// The command carries the domain event identifier as its message identifier, so a command sent again by a redelivery
/// is recognized as a duplicate by the Location service. A failure propagates, so the event is redelivered.
/// </remarks>
internal sealed class VenueCreatedDomainEventHandler(
    IVenueRepository venueRepository,
    IEventBus eventBus,
    ILogger<VenueCreatedDomainEventHandler> logger)
    : INotificationHandler<DomainEventNotification<VenueCreatedDomainEvent>>
{
    public async Task Handle(
        DomainEventNotification<VenueCreatedDomainEvent> notification,
        CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;

        var input = await venueRepository.GetGeocodingInputAsync(domainEvent.VenueId, cancellationToken);
        if (input is null)
        {
            logger.LogWarning("Venue {VenueId} no longer exists; geocoding is not requested.", domainEvent.VenueId);
            return;
        }

        // Skipping here only saves the geocoding call; the venue itself refuses to overwrite its coordinates.
        if (input.HasCoordinates)
            return;

        var command = new GeocodeVenueIntegrationCommand(
            domainEvent.VenueId.Value,
            input.Name,
            input.Street,
            input.City,
            input.Country,
            IgnoreCachedMiss: false);

        await eventBus.SendAsync(command, domainEvent.EventId, cancellationToken);
    }
}
