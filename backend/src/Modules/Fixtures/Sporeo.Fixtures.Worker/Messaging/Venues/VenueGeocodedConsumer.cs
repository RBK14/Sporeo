// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit;
using MediatR;
using Sporeo.Fixtures.Application.Venues.Commands.ApplyVenueGeocodingResult;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Location.Messaging.Contracts.Events;

namespace Sporeo.Fixtures.Worker.Messaging.Venues;

/// <summary>
/// Stores a location resolved by the Location service on the venue.
/// </summary>
internal sealed class VenueGeocodedConsumer(
    ISender sender,
    ILogger<VenueGeocodedConsumer> logger) : IConsumer<VenueGeocodedIntegrationEvent>
{
    /// <inheritdoc />
    public Task Consume(ConsumeContext<VenueGeocodedIntegrationEvent> context)
    {
        var message = context.Message;

        var command = new ApplyVenueGeocodingResultCommand(
            VenueId.FromValue(message.VenueId),
            new GeocodedVenueLocation(message.Latitude, message.Longitude, message.Street, message.City, message.Country),
            Failure: null);

        return sender.ApplyGeocodingResultAsync(command, logger, context.CancellationToken);
    }
}
