// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit;
using MassTransit.DependencyInjection;
using MassTransit.Middleware;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Domain.Events;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;

namespace Sporeo.BuildingBlocks.Infrastructure.Messaging.DomainEvents;

/// <summary>
/// EF Core interceptor that sends the pending domain events of the tracked aggregates to the queues mapped in
/// <see cref="EventBusCommandRouteOptions"/>, through the outbox of the context being saved.
/// </summary>
/// <remarks>
/// The events join the same save as the aggregates: outside a consumer they go to the bus outbox, inside a consumer
/// with the Entity Framework outbox to its outbox and transaction. Each message carries the
/// <see cref="IDomainEvent.EventId"/> as its message id, so the inbox of the consumer recognizes a redelivered event.
/// <para>
/// Inside a consumer without that outbox the scope would send straight to the broker before the save, so such a save
/// is refused; save the aggregates in a scope of their own or give the consumer the outbox.
/// </para>
/// <para>
/// Register it scoped and add it from the service provider of the scope that resolves the context. The send endpoint
/// provider is resolved only while saving: the bus outbox depends on the context, which would otherwise depend on it.
/// </para>
/// </remarks>
/// <param name="serviceProvider">The service provider of the scope that owns the context.</param>
/// <param name="routes">The queues of the domain event types.</param>
public sealed class DomainEventOutboxInterceptor(
    IServiceProvider serviceProvider,
    IOptions<EventBusCommandRouteOptions> routes) : SaveChangesInterceptor
{
    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">Thrown when tracked aggregates have pending domain events.</exception>
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        // Sending to the outbox is asynchronous, and an event must never be dropped silently.
        if (eventData.Context is not null && HasPendingDomainEvents(eventData.Context))
        {
            throw new InvalidOperationException(
                "Aggregates with pending domain events must be saved with SaveChangesAsync.");
        }

        return base.SavingChanges(eventData, result);
    }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">
    /// Thrown when a domain event type is not mapped to a queue, or when the scope is a consumer without the outbox.
    /// </exception>
    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null)
            await SendDomainEventsAsync(eventData.Context, cancellationToken);

        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private async Task SendDomainEventsAsync(DbContext context, CancellationToken cancellationToken)
    {
        if (!HasPendingDomainEvents(context))
            return;

        EnsureSendGoesThroughOutbox();

        var domainEvents = context.ChangeTracker
            .Entries<IHasDomainEvents>()
            .Select(entry => entry.Entity)
            .SelectMany(entity =>
            {
                var events = entity.DomainEvents.ToList();
                entity.ClearDomainEvents();
                return events;
            })
            .ToList();

        var sendEndpointProvider = serviceProvider.GetRequiredService<ISendEndpointProvider>();

        foreach (var domainEvent in domainEvents)
        {
            var eventType = domainEvent.GetType();
            if (!routes.Value.TryGetDestination(eventType, out var destinationAddress))
            {
                throw new InvalidOperationException(
                    $"No queue is mapped for domain event '{eventType.Name}'. Map it in EventBusCommandRouteOptions.");
            }

            var endpoint = await sendEndpointProvider.GetSendEndpoint(destinationAddress);
            var messageId = domainEvent.EventId;

            await endpoint.Send(
                domainEvent,
                eventType,
                Pipe.Execute<SendContext>(sendContext => sendContext.MessageId = messageId),
                cancellationToken);
        }
    }

    // Within a consumer the scope sends through its consume context, which is the outbox only when the endpoint
    // uses the Entity Framework outbox; otherwise the event would reach the broker before the save commits.
    private void EnsureSendGoesThroughOutbox()
    {
        var consumeContextProvider = serviceProvider.GetService<IScopedConsumeContextProvider>();
        if (consumeContextProvider is not { HasContext: true }
            || consumeContextProvider.GetContext() is OutboxConsumeContext)
        {
            return;
        }

        throw new InvalidOperationException(
            "Aggregates with pending domain events cannot be saved in the scope of a consumer without the Entity " +
            "Framework outbox. Use EventBusOutboxConsumerDefinition for the consumer, or save them in a scope of their own.");
    }

    private static bool HasPendingDomainEvents(DbContext context) =>
        context.ChangeTracker.Entries<IHasDomainEvents>().Any(entry => entry.Entity.DomainEvents.Count != 0);
}
