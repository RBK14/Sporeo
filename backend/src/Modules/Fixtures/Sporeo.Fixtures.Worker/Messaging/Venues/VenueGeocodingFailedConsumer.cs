// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit;
using MediatR;
using Sporeo.Fixtures.Application.Venues.Commands.ApplyVenueGeocodingResult;
using Sporeo.Fixtures.Domain.Venues.Enums;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Location.Messaging.Contracts.Events;

namespace Sporeo.Fixtures.Worker.Messaging.Venues;

/// <summary>
/// Records on the venue that the Location service could not resolve its location, so administrators can review it.
/// </summary>
internal sealed class VenueGeocodingFailedConsumer(
    ISender sender,
    ILogger<VenueGeocodingFailedConsumer> logger) : IConsumer<VenueGeocodingFailedIntegrationEvent>
{
    /// <inheritdoc />
    public Task Consume(ConsumeContext<VenueGeocodingFailedIntegrationEvent> context)
    {
        var message = context.Message;

        var status = message.Reason == GeocodingFailureReason.NotFound
            ? GeocodingStatus.NotFound
            : GeocodingStatus.Failed;

        var command = new ApplyVenueGeocodingResultCommand(
            VenueId.FromValue(message.VenueId),
            Location: null,
            new GeocodingFailure(status, message.ErrorCode));

        return sender.ApplyGeocodingResultAsync(command, logger, context.CancellationToken);
    }
}
