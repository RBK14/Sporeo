// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit;
using MediatR;
using Sporeo.Fixtures.Application.Venues.Commands.ApplyVenueGeocodingResult;
using Sporeo.Fixtures.Domain.Venues.Enums;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Location.Messaging.Contracts.Commands;

namespace Sporeo.Fixtures.Worker.Messaging.Venues;

/// <summary>
/// Records a failed geocoding on the venue when the Location service exhausted its retries and dead-lettered
/// the command, so the venue does not stay pending forever and administrators can retry it.
/// </summary>
internal sealed class GeocodeVenueFaultConsumer(
    ISender sender,
    ILogger<GeocodeVenueFaultConsumer> logger) : IConsumer<Fault<GeocodeVenueIntegrationCommand>>
{
    /// <summary>
    /// The error code recorded on a venue whose geocoding command was dead-lettered.
    /// </summary>
    public const string RetriesExhaustedErrorCode = "Geocoding.RetriesExhausted";

    /// <inheritdoc />
    public Task Consume(ConsumeContext<Fault<GeocodeVenueIntegrationCommand>> context)
    {
        var fault = context.Message;

        logger.LogError(
            "Geocoding of venue {VenueId} was dead-lettered after exhausting its retries. Last error: {Error}",
            fault.Message.VenueId,
            fault.Exceptions.FirstOrDefault()?.Message);

        var command = new ApplyVenueGeocodingResultCommand(
            VenueId.FromValue(fault.Message.VenueId),
            Location: null,
            new GeocodingFailure(GeocodingStatus.Failed, RetriesExhaustedErrorCode));

        return sender.ApplyGeocodingResultAsync(command, logger, context.CancellationToken);
    }
}
