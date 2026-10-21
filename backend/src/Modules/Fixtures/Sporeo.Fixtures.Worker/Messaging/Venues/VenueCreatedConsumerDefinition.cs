using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.DomainEvents;
using Sporeo.Fixtures.Domain.Venues.Events;
using Sporeo.Fixtures.Infrastructure.Persistence.Messaging;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;

namespace Sporeo.Fixtures.Worker.Messaging.Venues;

/// <summary>
/// Listens on <see cref="FixturesDomainEventQueues.VenueCreated"/>.
/// </summary>
internal sealed class VenueCreatedConsumerDefinition(IOptions<EventBusRetryOptions> retryOptions)
    : DomainEventOutboxConsumerDefinition<VenueCreatedDomainEvent, FixturesDbContext>(
        retryOptions,
        FixturesDomainEventQueues.VenueCreated);
