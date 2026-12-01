// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MediatR;
using Microsoft.Extensions.Logging;
using Sporeo.BuildingBlocks.Application.Messaging.DomainEvents;
using Sporeo.BuildingBlocks.Application.Messaging;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Venues.Events;
using Sporeo.Location.Messaging.Contracts.Commands;

namespace Sporeo.Fixtures.Application.Venues.EventHandlers;

/// <summary>
/// Handles a geocoding request for a venue (its first geocoding after creation, or an administrator's retry)
/// by asking the Location service to geocode it.
/// </summary>
/// <remarks>
/// The command carries the domain event identifier as its message identifier, so a command sent again by a redelivery
/// is recognized as a duplicate by the Location service, while every new request (for example each administrator's retry)
/// is not. A failure propagates, so the event is redelivered.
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
            logger.LogWarning("Venue {VenueId} no longer exists; the geocoding request is dropped.", domainEvent.VenueId);
            return;
        }

        // Coordinates stored since the request was raised make it unnecessary. Skipping here only saves
        // the geocoding call; the venue itself refuses to overwrite its coordinates.
        if (input.HasCoordinates)
            return;

        // A retry must reach the provider even when an earlier lookup of the same address was cached as not found;
        // the first geocoding of a new venue may use that cached miss.
        var command = new GeocodeVenueIntegrationCommand(
            domainEvent.VenueId.Value,
            input.Name,
            input.Street,
            input.City,
            input.Country,
            domainEvent.IgnoreCachedMiss);

        await eventBus.SendAsync(command, domainEvent.EventId, cancellationToken);
    }
}
