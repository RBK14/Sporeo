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
    // The endpoint stops once half of the last few leagues within a minute failed on an unavailable provider, and
    // starts again five minutes later; the waiting leagues keep their redeliveries meanwhile. A Retry-After of the
    // provider is not honored: the restart timeout applies to every outage.
    private const int KillSwitchActivationThreshold = 3;
    private const double KillSwitchTripThreshold = 0.5;
    private static readonly TimeSpan KillSwitchTrackingPeriod = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan KillSwitchRestartTimeout = TimeSpan.FromMinutes(5);

    public LeagueMonitoringEnabledConsumerDefinition(IOptions<EventBusRetryOptions> retryOptions)
        : base(retryOptions)
    {
        EndpointName = FixturesDomainEventQueues.LeagueMonitoringEnabled;

        // Leagues are synchronized one at a time, so the provider is not flooded.
        ConcurrentMessageLimit = 1;
    }

    protected override void ConfigureEndpoint(IReceiveEndpointConfigurator endpointConfigurator) =>
        endpointConfigurator.UseKillSwitch(options => options
            .SetActivationThreshold(KillSwitchActivationThreshold)
            .SetTripThreshold(KillSwitchTripThreshold)
            .SetTrackingPeriod(KillSwitchTrackingPeriod)
            .SetRestartTimeout(KillSwitchRestartTimeout)
            .SetExceptionFilter(filter => filter.Handle<DependencyUnavailableException>()));

    // Retrying within seconds would find the provider unavailable again; the league waits for a delayed redelivery.
    protected override void ConfigureImmediateRetry(IRetryConfigurator retry) =>
        retry.Ignore<DependencyUnavailableException>();
}
