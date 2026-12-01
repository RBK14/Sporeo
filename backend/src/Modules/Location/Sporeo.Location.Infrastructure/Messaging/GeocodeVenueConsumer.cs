// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit;
using Microsoft.Extensions.Logging;
using Sporeo.Location.Core.Geocoding.Abstractions;
using Sporeo.Location.Messaging.Contracts.Commands;
using Sporeo.Location.Messaging.Contracts.Events;
using Errors = Sporeo.Location.Core.Common.Errors;

namespace Sporeo.Location.Infrastructure.Messaging;

/// <summary>
/// Geocodes a venue and publishes the outcome.
/// </summary>
/// <remarks>
/// Runs inside the Entity Framework inbox and outbox: a command delivered again with the same message identifier is
/// skipped, and the outcome is published only when the command is marked as consumed.
/// A failure that a retry may fix throws <see cref="GeocodingTransientException"/>; once the retries are exhausted,
/// the command is dead-lettered and a <c>Fault</c> is published.
/// </remarks>
internal sealed class GeocodeVenueConsumer(
    IGeocodingService geocodingService,
    ILogger<GeocodeVenueConsumer> logger) : IConsumer<GeocodeVenueIntegrationCommand>
{
    // Retrying cannot change these answers: the provider found nothing, or answered with data that cannot be used.
    private static readonly Dictionary<string, GeocodingFailureReason> PermanentFailures = new(StringComparer.Ordinal)
    {
        [Errors.Geocoding.NotFound.Code] = GeocodingFailureReason.NotFound,
        // The contract has no separate reason: an area-only hit is stored as not found, with its own error code.
        [Errors.Geocoding.Imprecise.Code] = GeocodingFailureReason.NotFound,
        [Errors.Geocoding.ParseError.Code] = GeocodingFailureReason.Failed,
        [Errors.Coordinates.InvalidLatitude.Code] = GeocodingFailureReason.Failed,
        [Errors.Coordinates.InvalidLongitude.Code] = GeocodingFailureReason.Failed
    };

    public async Task Consume(ConsumeContext<GeocodeVenueIntegrationCommand> context)
    {
        var command = context.Message;

        var locationResult = await geocodingService.GetVenueLocationAsync(
            command.Name,
            command.Street,
            command.City,
            command.Country,
            command.IgnoreCachedMiss,
            context.CancellationToken);

        if (locationResult.IsSuccess)
        {
            var location = locationResult.Value;

            await context.Publish(new VenueGeocodedIntegrationEvent(
                command.VenueId,
                location.Coordinates.Latitude,
                location.Coordinates.Longitude,
                location.Address?.Street,
                location.Address?.City,
                location.Address?.Country));

            return;
        }

        if (!PermanentFailures.TryGetValue(locationResult.Error.Code, out var reason))
            throw new GeocodingTransientException(locationResult.Error);

        logger.LogWarning(
            "Geocoding failed for venue {VenueId}. Reason: {Error}",
            command.VenueId,
            locationResult.Error);

        await context.Publish(new VenueGeocodingFailedIntegrationEvent(
            command.VenueId,
            reason,
            locationResult.Error.Code));
    }
}
