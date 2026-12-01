// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;

namespace Sporeo.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// Consumer definition that applies the shared retry policy to the consumer's endpoint.
/// Register a consumer with it only when it deliberately runs without the inbox and outbox;
/// otherwise use <see cref="EventBusOutboxConsumerDefinition{TConsumer, TDbContext}"/>.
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
        ConfigureEndpoint(endpointConfigurator);

        endpointConfigurator.UseEventBusRetryPolicy(_retryOptions, ConfigureImmediateRetry);
    }

    /// <summary>
    /// Configures the endpoint itself, such as the prefetch count, before any filter is added.
    /// </summary>
    /// <param name="endpointConfigurator">The receive endpoint to configure.</param>
    protected virtual void ConfigureEndpoint(IReceiveEndpointConfigurator endpointConfigurator)
    {
    }

    /// <summary>
    /// Adds exception filters to the in-memory retries only, for failures that a retry within seconds cannot fix,
    /// such as a rate limit; they still reach the delayed redeliveries.
    /// </summary>
    /// <param name="retry">The in-memory retry to configure.</param>
    protected virtual void ConfigureImmediateRetry(IRetryConfigurator retry)
    {
    }
}
