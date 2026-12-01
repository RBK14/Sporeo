// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Infrastructure.Messaging;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;
using Sporeo.Fixtures.Infrastructure.Persistence.Messaging;

namespace Sporeo.Fixtures.Worker.Messaging.Catalogs;

/// <summary>
/// Configures the <see cref="FixturesDomainEventQueues.CatalogRefreshRequested"/> endpoint.
/// </summary>
/// <remarks>
/// A deliberate exception to the standard: no Entity Framework inbox or outbox. The consumer writes nothing to the
/// database and sends nothing; it only fires a Quartz job, and a duplicate is absorbed by the cooldown of the refresh.
/// </remarks>
internal sealed class CatalogRefreshRequestedConsumerDefinition
    : EventBusConsumerDefinition<CatalogRefreshRequestedConsumer>
{
    public CatalogRefreshRequestedConsumerDefinition(IOptions<EventBusRetryOptions> retryOptions)
        : base(retryOptions)
    {
        EndpointName = FixturesDomainEventQueues.CatalogRefreshRequested;
    }
}
