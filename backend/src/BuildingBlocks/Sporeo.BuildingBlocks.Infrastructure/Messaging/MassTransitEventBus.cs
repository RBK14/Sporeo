// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Application.Messaging;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;

namespace Sporeo.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// MassTransit-backed <see cref="IEventBus"/>.
/// </summary>
/// <remarks>
/// Each command type must be mapped to its queue in <see cref="EventBusCommandRouteOptions"/>
/// by the module that sends it. With the standard outbox the endpoints of the scope write to the outbox of the
/// service's DbContext, which delivers the messages once the scope saves it.
/// Registered by <c>AddEventBusPort</c>.
/// </remarks>
internal sealed class MassTransitEventBus(
    ISendEndpointProvider sendEndpointProvider,
    IPublishEndpoint publishEndpoint,
    IOptions<EventBusCommandRouteOptions> commandRoutes) : IEventBus
{
    /// <inheritdoc />
    public async Task SendAsync<TCommand>(TCommand command, Guid messageId, CancellationToken cancellationToken = default)
        where TCommand : class
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!commandRoutes.Value.TryGetDestination(typeof(TCommand), out var destinationAddress))
        {
            throw new InvalidOperationException(
                $"No queue is mapped for command '{typeof(TCommand).Name}'. Map it in EventBusCommandRouteOptions.");
        }

        var endpoint = await sendEndpointProvider.GetSendEndpoint(destinationAddress);

        await endpoint.Send(command, WithMessageId<SendContext<TCommand>>(messageId), cancellationToken);
    }

    /// <inheritdoc />
    public Task PublishAsync<TEvent>(TEvent integrationEvent, Guid messageId, CancellationToken cancellationToken = default)
        where TEvent : class
    {
        ArgumentNullException.ThrowIfNull(integrationEvent);

        return publishEndpoint.Publish(integrationEvent, WithMessageId<PublishContext<TEvent>>(messageId), cancellationToken);
    }

    private static IPipe<TContext> WithMessageId<TContext>(Guid messageId)
        where TContext : class, SendContext =>
        Pipe.Execute<TContext>(context => context.MessageId = messageId);
}
