// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Infrastructure.Messaging;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.DomainEvents;
using Sporeo.Fixtures.Domain.Venues.Events;
using Sporeo.Fixtures.Infrastructure.Persistence.Messaging;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;

namespace Sporeo.Fixtures.Worker.Messaging.Venues;

/// <summary>
/// Listens on <see cref="FixturesDomainEventQueues.VenueGeocodingRequested"/>.
/// </summary>
internal sealed class VenueGeocodingRequestedConsumerDefinition
    : EventBusOutboxConsumerDefinition<DomainEventConsumer<VenueGeocodingRequestedDomainEvent>, FixturesDbContext>
{
    public VenueGeocodingRequestedConsumerDefinition(IOptions<EventBusRetryOptions> retryOptions)
        : base(retryOptions) =>
        EndpointName = FixturesDomainEventQueues.VenueGeocodingRequested;
}
