using MassTransit;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.EventBus.Configuration;

namespace Sporeo.BuildingBlocks.Infrastructure.Messaging.EventBus;

/// <summary>
/// Consumer definition that applies the shared retry policy to the consumer's endpoint.
/// Register a consumer with it when the endpoint needs no further configuration.
/// </summary>
/// <typeparam name="TConsumer">The consumer type.</typeparam>
public class EventBusConsumerDefinition<TConsumer> : ConsumerDefinition<TConsumer>
    where TConsumer : class, IConsumer
{
    private readonly EventBusRetryOptions _retryOptions;

    /// <summary>
    /// Initializes a new instance of the <see cref="EventBusConsumerDefinition{TConsumer}"/> class.
    /// </summary>
    /// <param name="retryOptions">The shared retry budget.</param>
    public EventBusConsumerDefinition(IOptions<EventBusRetryOptions> retryOptions)
    {
        _retryOptions = retryOptions.Value;
    }

    /// <inheritdoc />
    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<TConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        endpointConfigurator.UseEventBusRetryPolicy(_retryOptions);
    }
}
