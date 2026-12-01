// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Application.Messaging.DomainEvents;
using Sporeo.BuildingBlocks.Infrastructure.Messaging;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.DomainEvents;
using Sporeo.Fixtures.Domain.Leagues.Events;
using Sporeo.Fixtures.Infrastructure.Persistence.Messaging;

namespace Sporeo.Fixtures.Worker.Messaging.Leagues;

/// <summary>
/// Configures the <see cref="FixturesDomainEventQueues.LeagueMonitoringEnabled"/> endpoint: one league at a time, no
/// quick retries while the external provider is unavailable, and a pause of the endpoint after a series of them.
/// </summary>
/// <remarks>
/// A deliberate exception to the standard: no Entity Framework inbox or outbox. The handler calls the external
/// provider and synchronizes in scopes of its own, so a consumer transaction would only stay open across the HTTP
/// calls without covering the writes; the synchronization is an idempotent upsert, so a duplicate does no harm.
/// Saving aggregates with domain events in the scope of this consumer is therefore refused by
/// <see cref="DomainEventOutboxInterceptor"/>; such writes belong in scopes of their own.
/// </remarks>
internal sealed class LeagueMonitoringEnabledConsumerDefinition
    : EventBusConsumerDefinition<DomainEventConsumer<LeagueMonitoringEnabledDomainEvent>>
{
    // Retry-After is honored by the TheSportsDB HTTP client. RateLimited reaches this consumer only after a lasting
    // block; the pause duration then applies as for any other provider outage.
    private readonly DependencyOutagePauseSettings _pause;
    private readonly TimeProvider _timeProvider;

    // The settings are registered only by the endpoint tests; the host uses the defaults.
    public LeagueMonitoringEnabledConsumerDefinition(
        IOptions<EventBusRetryOptions> retryOptions,
        DependencyOutagePauseSettings? pause = null,
        TimeProvider? timeProvider = null)
        : base(retryOptions)
    {
        _pause = pause ?? DependencyOutagePauseSettings.Default;
        _timeProvider = timeProvider ?? TimeProvider.System;
        EndpointName = FixturesDomainEventQueues.LeagueMonitoringEnabled;

        // Leagues are synchronized one at a time, so the provider is not flooded and a pause holds the whole endpoint.
        ConcurrentMessageLimit = 1;
    }

    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<DomainEventConsumer<LeagueMonitoringEnabledDomainEvent>> consumerConfigurator,
        IRegistrationContext context)
    {
        base.ConfigureConsumer(endpointConfigurator, consumerConfigurator, context);

        // In the consumer pipe, so inside the retries and redeliveries: every attempt counts and waits out a pause.
        consumerConfigurator.UseFilter(
            new DependencyOutagePauseFilter<DomainEventConsumer<LeagueMonitoringEnabledDomainEvent>>(_pause, _timeProvider));
    }

    // Retrying within seconds would find the provider unavailable again; the league waits for a delayed redelivery.
    protected override void ConfigureImmediateRetry(IRetryConfigurator retry) =>
        retry.Ignore<DependencyUnavailableException>();
}
