// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;

namespace Sporeo.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// The standard consumer definition: the shared retry policy wrapping the Entity Framework inbox and outbox of
/// <typeparamref name="TDbContext"/>. Duplicates are dropped by the inbox, and the messages the consumer publishes or
/// sends are saved in the same transaction as its changes.
/// </summary>
/// <remarks>
/// The filters are always added in the same order: delayed redelivery, in-memory retry, then the outbox, so every
/// attempt runs in a transaction of its own. Derived definitions cannot change that order; they adjust the endpoint
/// through <see cref="EventBusConsumerDefinition{TConsumer}.ConfigureEndpoint"/> and
/// <see cref="EventBusConsumerDefinition{TConsumer}.ConfigureImmediateRetry"/>.
/// The bus must register the outbox of the same context with
/// <see cref="BusRegistrationOutboxExtensions.AddEventBusOutbox{TDbContext}(IBusRegistrationConfigurator, Microsoft.Extensions.Configuration.IConfiguration)"/>.
/// </remarks>
/// <typeparam name="TConsumer">The consumer type.</typeparam>
/// <typeparam name="TDbContext">The context the consumer writes to, which holds the inbox and outbox tables.</typeparam>
public class EventBusOutboxConsumerDefinition<TConsumer, TDbContext> : EventBusConsumerDefinition<TConsumer>
    where TConsumer : class, IConsumer
    where TDbContext : DbContext
{
    /// <summary>
    /// Initializes a new instance of the <see cref="EventBusOutboxConsumerDefinition{TConsumer, TDbContext}"/> class.
    /// </summary>
    /// <param name="retryOptions">The shared retry budget.</param>
    public EventBusOutboxConsumerDefinition(IOptions<EventBusRetryOptions> retryOptions)
        : base(retryOptions)
    {
    }

    /// <inheritdoc />
    protected sealed override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<TConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        base.ConfigureConsumer(endpointConfigurator, consumerConfigurator, context);

        endpointConfigurator.UseEntityFrameworkOutbox<TDbContext>(context);
    }
}
