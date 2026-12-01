// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit;
using MediatR;
using Sporeo.BuildingBlocks.Application.Messaging.DomainEvents;
using Sporeo.BuildingBlocks.Domain.Events;

namespace Sporeo.BuildingBlocks.Infrastructure.Messaging.DomainEvents;

/// <summary>
/// Hands a domain event received from its queue to the MediatR handlers of
/// <see cref="DomainEventNotification{TDomainEvent}"/>.
/// </summary>
/// <remarks>
/// A handler that fails throws, so the event is retried by the policy of the endpoint.
/// </remarks>
/// <typeparam name="TDomainEvent">The type of the domain event.</typeparam>
/// <param name="publisher">The MediatR publisher.</param>
public sealed class DomainEventConsumer<TDomainEvent>(IPublisher publisher) : IConsumer<TDomainEvent>
    where TDomainEvent : class, IDomainEvent
{
    /// <inheritdoc />
    public Task Consume(ConsumeContext<TDomainEvent> context) =>
        publisher.Publish(new DomainEventNotification<TDomainEvent>(context.Message), context.CancellationToken);
}
