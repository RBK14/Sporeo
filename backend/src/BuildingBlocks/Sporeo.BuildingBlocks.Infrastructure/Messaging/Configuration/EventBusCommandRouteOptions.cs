// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;

/// <summary>
/// The queues that commands sent through the event bus are delivered to.
/// Configure it in the module that sends a command, for example
/// <c>services.Configure&lt;EventBusCommandRouteOptions&gt;(routes =&gt; routes.Map&lt;TCommand&gt;("queue-name"))</c>.
/// </summary>
public sealed class EventBusCommandRouteOptions
{
    private readonly Dictionary<Type, Uri> _routes = [];

    /// <summary>
    /// Routes commands of type <typeparamref name="TCommand"/> to a queue.
    /// </summary>
    /// <typeparam name="TCommand">The type of the integration command.</typeparam>
    /// <param name="queueName">The name of the queue owned by the service that handles the command.</param>
    public void Map<TCommand>(string queueName)
        where TCommand : class
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queueName);

        _routes[typeof(TCommand)] = new Uri($"queue:{queueName}");
    }

    /// <summary>
    /// Gets the destination queue address of a command type.
    /// </summary>
    /// <param name="commandType">The type of the integration command.</param>
    /// <param name="destinationAddress">The queue address, when the command is mapped.</param>
    /// <returns><see langword="true"/> when the command is mapped to a queue.</returns>
    public bool TryGetDestination(Type commandType, out Uri destinationAddress) =>
        _routes.TryGetValue(commandType, out destinationAddress!);
}
