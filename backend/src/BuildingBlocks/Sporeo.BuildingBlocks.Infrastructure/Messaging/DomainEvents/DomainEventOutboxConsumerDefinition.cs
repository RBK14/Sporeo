using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Domain.Events;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;

namespace Sporeo.BuildingBlocks.Infrastructure.Messaging.DomainEvents;

/// <summary>
/// Configures the queue of a domain event on top of the standard definition (the shared retry policy and the
/// Entity Framework inbox and outbox), so the messages its handlers send join the transaction of the consumer.
/// </summary>
/// <remarks>
/// Derive one definition per domain event and pass the queue the event is mapped to in
/// <see cref="EventBusCommandRouteOptions"/>: <see cref="DomainEventOutboxInterceptor"/> sends the event there, so the
/// endpoint must listen on the same name.
/// </remarks>
/// <typeparam name="TDomainEvent">The type of the domain event.</typeparam>
/// <typeparam name="TDbContext">The context that holds the outbox and inbox tables.</typeparam>
public abstract class DomainEventOutboxConsumerDefinition<TDomainEvent, TDbContext>
    : EventBusOutboxConsumerDefinition<DomainEventConsumer<TDomainEvent>, TDbContext>
    where TDomainEvent : class, IDomainEvent
    where TDbContext : DbContext
{
    /// <summary>
    /// Initializes the definition of the endpoint listening on <paramref name="queueName"/>.
    /// </summary>
    /// <param name="retryOptions">The shared retry options.</param>
    /// <param name="queueName">The queue the domain event is mapped to.</param>
    protected DomainEventOutboxConsumerDefinition(IOptions<EventBusRetryOptions> retryOptions, string queueName)
        : base(retryOptions)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queueName);

        EndpointName = queueName;
    }
}
