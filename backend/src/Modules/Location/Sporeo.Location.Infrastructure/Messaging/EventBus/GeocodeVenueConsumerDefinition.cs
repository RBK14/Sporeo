using MassTransit;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.EventBus;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.EventBus.Configuration;
using Sporeo.Location.Messaging.Contracts;
using Sporeo.Location.Infrastructure.Persistence;
using Errors = Sporeo.Location.Core.Common.Errors;

namespace Sporeo.Location.Infrastructure.Messaging.EventBus;

/// <summary>
/// Configures the <see cref="LocationQueues.GeocodeVenue"/> endpoint: the shared retry policy and the
/// Entity Framework inbox and outbox that make the consumer idempotent.
/// </summary>
internal sealed class GeocodeVenueConsumerDefinition : ConsumerDefinition<GeocodeVenueConsumer>
{
    // A few messages are prefetched so the next one is ready, but not so many that they wait unacknowledged
    // behind the one-request-per-second provider limit.
    private const ushort PrefetchCount = 4;

    private readonly EventBusRetryOptions _retryOptions;

    public GeocodeVenueConsumerDefinition(IOptions<EventBusRetryOptions> retryOptions)
    {
        _retryOptions = retryOptions.Value;

        EndpointName = LocationQueues.GeocodeVenue;

        // The provider accepts one request per second per process, so parallel messages would only wait for each other.
        ConcurrentMessageLimit = 1;
    }

    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<GeocodeVenueConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        if (endpointConfigurator is IRabbitMqReceiveEndpointConfigurator rabbitMq)
            rabbitMq.PrefetchCount = PrefetchCount;

        // Retrying a rate-limited request within seconds would hit the limit again; it waits for a delayed redelivery.
        endpointConfigurator.UseEventBusRetryPolicy(
            _retryOptions,
            retry => retry.Ignore<GeocodingTransientException>(
                exception => exception.ErrorCode == Errors.Geocoding.RateLimited.Code));

        endpointConfigurator.UseEntityFrameworkOutbox<LocationDbContext>(context);
    }
}
