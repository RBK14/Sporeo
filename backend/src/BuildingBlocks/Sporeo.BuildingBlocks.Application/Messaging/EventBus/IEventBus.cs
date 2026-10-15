namespace Sporeo.BuildingBlocks.Application.Messaging.EventBus;

/// <summary>
/// Port for exchanging integration messages with other services through the message broker.
/// </summary>
/// <remarks>
/// Delivery is at-least-once, so every message carries an explicit identifier that consumers use to detect duplicates.
/// Pass an identifier that stays the same when the message is sent again, for example the identifier of the domain event
/// that caused it, so a message resent by the outbox is recognized as a duplicate.
/// </remarks>
public interface IEventBus
{
    /// <summary>
    /// Sends a command to the single endpoint that owns it.
    /// </summary>
    /// <typeparam name="TCommand">The type of the integration command.</typeparam>
    /// <param name="command">The command to send.</param>
    /// <param name="messageId">The stable identifier consumers use to detect duplicates.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when the broker has accepted the command.</returns>
    Task SendAsync<TCommand>(TCommand command, Guid messageId, CancellationToken cancellationToken = default)
        where TCommand : class;

    /// <summary>
    /// Publishes an event to every subscribed endpoint.
    /// </summary>
    /// <typeparam name="TEvent">The type of the integration event.</typeparam>
    /// <param name="integrationEvent">The event to publish.</param>
    /// <param name="messageId">The stable identifier consumers use to detect duplicates.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when the broker has accepted the event.</returns>
    Task PublishAsync<TEvent>(TEvent integrationEvent, Guid messageId, CancellationToken cancellationToken = default)
        where TEvent : class;
}
