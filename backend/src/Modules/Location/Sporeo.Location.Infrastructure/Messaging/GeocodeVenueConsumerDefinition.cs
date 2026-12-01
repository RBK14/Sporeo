// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;
using Sporeo.BuildingBlocks.Infrastructure.Messaging;
using Sporeo.Location.Messaging.Contracts;
using Sporeo.Location.Infrastructure.Persistence;
using Errors = Sporeo.Location.Core.Common.Errors;

namespace Sporeo.Location.Infrastructure.Messaging;

/// <summary>
/// Configures the <see cref="LocationQueues.GeocodeVenue"/> endpoint on top of the standard definition (the shared
/// retry policy and the Entity Framework inbox and outbox): one message at a time and no quick retries of a rate limit.
/// </summary>
internal sealed class GeocodeVenueConsumerDefinition
    : EventBusOutboxConsumerDefinition<GeocodeVenueConsumer, LocationDbContext>
{
    // A few messages are prefetched so the next one is ready, but not so many that they wait unacknowledged
    // behind the one-request-per-second provider limit.
    private const ushort PrefetchCount = 4;

    public GeocodeVenueConsumerDefinition(IOptions<EventBusRetryOptions> retryOptions)
        : base(retryOptions)
    {
        EndpointName = LocationQueues.GeocodeVenue;

        // The provider accepts one request per second per process, so parallel messages would only wait for each other.
        ConcurrentMessageLimit = 1;
    }

    protected override void ConfigureEndpoint(IReceiveEndpointConfigurator endpointConfigurator)
    {
        if (endpointConfigurator is IRabbitMqReceiveEndpointConfigurator rabbitMq)
            rabbitMq.PrefetchCount = PrefetchCount;
    }

    // Retrying a rate-limited request within seconds would hit the limit again; it waits for a delayed redelivery.
    protected override void ConfigureImmediateRetry(IRetryConfigurator retry) =>
        retry.Ignore<GeocodingTransientException>(
            exception => exception.ErrorCode == Errors.Geocoding.RateLimited.Code);
}
