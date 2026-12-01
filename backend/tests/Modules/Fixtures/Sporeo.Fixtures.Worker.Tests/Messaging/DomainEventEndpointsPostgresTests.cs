// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Collections.Concurrent;
using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Sporeo.BuildingBlocks.Application.Messaging;
using Sporeo.BuildingBlocks.Domain.Events;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.BuildingBlocks.Infrastructure;
using Sporeo.BuildingBlocks.Infrastructure.Messaging;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Serialization;
using Sporeo.Fixtures.Application;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Domain.Leagues.Events;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.Events;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Fixtures.Infrastructure.Persistence;
using Sporeo.Fixtures.Infrastructure.Persistence.Messaging;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;
using Sporeo.Fixtures.Worker.Messaging.Leagues;
using Sporeo.Fixtures.Worker.Tests.Infrastructure;
using Sporeo.Location.Messaging.Contracts;
using Sporeo.Location.Messaging.Contracts.Commands;
using Sporeo.Testing.Postgres;
using AppErrors = Sporeo.Fixtures.Application.Common.Errors;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;

namespace Sporeo.Fixtures.Worker.Tests.Messaging;

/// <summary>
/// Runs the consumers of the domain events with their production endpoint configuration: the Entity Framework inbox
/// and outbox on PostgreSQL where the standard applies, and the shared retry policy with short intervals.
/// </summary>
[Collection(WorkerPostgresCollection.Name)]
public sealed class DomainEventEndpointsPostgresTests : IAsyncLifetime
{
    private const string DatabaseName = "Sporeo_Fixtures_EventBus_Tests";

    private readonly IExternalProviderGateway _gateway = Substitute.For<IExternalProviderGateway>();
    private ServiceProvider? _provider;
    private ITestHarness _harness = null!;

    public async Task InitializeAsync()
    {
        await PostgresTestDatabase.PrepareDatabaseAsync(DatabaseName);

        // The seeded leagues raise events of their own; without a provider they are skipped as not found.
        _gateway.FetchShortTermFixturesAsync(Arg.Any<LeagueId>(), Arg.Any<CancellationToken>())
            .Returns(call => Result.Failure<IReadOnlyList<ExternalProviderFixtureDto>>(
                DomainErrors.League.NotFound(call.Arg<LeagueId>())));
    }

    public async Task DisposeAsync()
    {
        if (_provider is null)
            return;

        await _harness.Stop();
        await _provider.DisposeAsync();
    }

    [Fact]
    public async Task VenueGeocodingRequested_SentTwiceWithSameMessageId_ShouldSendOneGeocodingCommandWithTheEventId()
    {
        await StartBusAsync(redeliveryLimit: 1);
        var venue = Venue.CreateManually("National Stadium", Address.Create(null, "Warsaw", "Poland").Value).Value;
        var domainEvent = venue.DomainEvents.OfType<VenueGeocodingRequestedDomainEvent>().Single();

        // The test sends both copies itself. Saved with the venue, the event would also go to the bus outbox, and that
        // copy would race the first send for the inbox row lock; the retry delay of the conflict (40001) can outlast
        // the harness inactivity window before the command is sent.
        venue.ClearDomainEvents();
        await SaveAsync(venue);

        await SendDomainEventAsync(FixturesDomainEventQueues.VenueGeocodingRequested, domainEvent);
        (await _harness.Consumed.Any<GeocodeVenueIntegrationCommand>()).Should().BeTrue();

        await SendDomainEventAsync(FixturesDomainEventQueues.VenueGeocodingRequested, domainEvent);
        await _harness.InactivityTask;

        var command = _harness.Consumed.Select<GeocodeVenueIntegrationCommand>().Should().ContainSingle().Subject;
        command.Context.MessageId.Should().Be(domainEvent.EventId);
        command.Context.Message.VenueId.Should().Be(venue.Id.Value);
        command.Context.Message.IgnoreCachedMiss.Should().BeFalse();
    }

    [Fact]
    public async Task ConsumerWithOutbox_SavingAnAggregateWithDomainEvents_ShouldDeliverTheEventsThroughItsOutbox()
    {
        await StartBusAsync(redeliveryLimit: 0);
        var venueName = $"Outbox Stadium {Guid.NewGuid():N}";

        await _harness.Bus.Publish(new CreateTestVenue(venueName));

        (await _harness.Consumed.Any<GeocodeVenueIntegrationCommand>()).Should().BeTrue();
        (await _harness.Published.Any<Fault<CreateTestVenue>>()).Should().BeFalse();
        await using var scope = _provider!.CreateAsyncScope();
        var venue = scope.ServiceProvider.GetRequiredService<FixturesDbContext>().Venues.Single(v => v.Name == venueName);
        _harness.Consumed.Select<GeocodeVenueIntegrationCommand>()
            .Should().Contain(command => command.Context.Message.VenueId == venue.Id.Value);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task LeagueMonitoringEnabled_WhenProviderIsUnavailable_ShouldSkipImmediateRetriesAndFaultAfterRedeliveries(
        int redeliveryLimit)
    {
        await StartBusAsync(redeliveryLimit);
        var leagueId = LeagueId.New();
        _gateway.FetchShortTermFixturesAsync(leagueId, Arg.Any<CancellationToken>())
            .Returns(Result.Failure<IReadOnlyList<ExternalProviderFixtureDto>>(AppErrors.ExternalProvider.Unavailable));

        await SendDomainEventAsync(
            FixturesDomainEventQueues.LeagueMonitoringEnabled,
            new LeagueMonitoringEnabledDomainEvent(leagueId));

        (await _harness.Published.Any<Fault<LeagueMonitoringEnabledDomainEvent>>()).Should().BeTrue();
        await _gateway.Received(redeliveryLimit + 1).FetchShortTermFixturesAsync(leagueId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LeagueMonitoringEnabled_WhenProviderStaysUnavailable_ShouldPauseTheEndpointAndResumeWithoutSpendingTheRedeliveries()
    {
        var pauseDuration = TimeSpan.FromSeconds(3);
        await StartBusAsync(
            redeliveryLimit: 20,
            new DependencyOutagePauseSettings(FailuresBeforePause: 3, pauseDuration));

        var providerAvailable = false;
        var calls = 0;
        var synchronized = new ConcurrentDictionary<LeagueId, bool>();
        var leagueIds = Enumerable.Range(0, 4).Select(_ => LeagueId.New()).ToList();
        foreach (var leagueId in leagueIds)
        {
            _gateway.FetchShortTermFixturesAsync(leagueId, Arg.Any<CancellationToken>())
                .Returns(_ =>
                {
                    Interlocked.Increment(ref calls);
                    if (!Volatile.Read(ref providerAvailable))
                        return Result.Failure<IReadOnlyList<ExternalProviderFixtureDto>>(AppErrors.ExternalProvider.Unavailable);

                    synchronized[leagueId] = true;
                    return Result.Success<IReadOnlyList<ExternalProviderFixtureDto>>([]);
                });
        }

        foreach (var leagueId in leagueIds)
        {
            await SendDomainEventAsync(
                FixturesDomainEventQueues.LeagueMonitoringEnabled,
                new LeagueMonitoringEnabledDomainEvent(leagueId));
        }

        // The endpoint pauses after a few failures in a row, so the provider is no longer called during the pause,
        // although the redeliveries alone would call it every few milliseconds.
        await WaitUntilAsync(() => Volatile.Read(ref calls) >= 3, TimeSpan.FromSeconds(10));
        await Task.Delay(TimeSpan.FromMilliseconds(500));
        var callsWhenPaused = Volatile.Read(ref calls);
        await Task.Delay(TimeSpan.FromSeconds(1));

        Volatile.Read(ref calls).Should().Be(callsWhenPaused);
        callsWhenPaused.Should().BeLessThan(20);
        (await _harness.Published.Any<Fault<LeagueMonitoringEnabledDomainEvent>>(
            new CancellationTokenSource(TimeSpan.FromMilliseconds(100)).Token)).Should().BeFalse();

        // Once the pause is over, every waiting league is synchronized with the redeliveries it kept.
        Volatile.Write(ref providerAvailable, true);
        await WaitUntilAsync(() => synchronized.Count == leagueIds.Count, pauseDuration + TimeSpan.FromSeconds(10));

        (await _harness.Published.Any<Fault<LeagueMonitoringEnabledDomainEvent>>(
            new CancellationTokenSource(TimeSpan.FromMilliseconds(100)).Token)).Should().BeFalse();
    }

    private static async Task WaitUntilAsync(Func<bool> condition, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException($"The condition was not met within {timeout}.");

            await Task.Delay(TimeSpan.FromMilliseconds(50));
        }
    }

    private async Task StartBusAsync(int redeliveryLimit, DependencyOutagePauseSettings? pause = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:fixtures-db"] = PostgresTestDatabase.CreateConnectionString(DatabaseName)
            })
            .Build();

        _provider = new ServiceCollection()
            .AddLogging()
            .AddApplication(includeDomainEventHandlers: true)
            .AddPersistence(configuration)
            .AddSingleton(_gateway)
            .AddSingleton(pause ?? DependencyOutagePauseSettings.Default)
            .AddEventBusPort()
            .Configure<EventBusCommandRouteOptions>(DependencyInjection.MapCommandRoutes)
            .Configure<EventBusRetryOptions>(options =>
            {
                options.ImmediateRetryLimit = 3;
                options.ImmediateMinInterval = TimeSpan.FromMilliseconds(10);
                options.ImmediateMaxInterval = TimeSpan.FromMilliseconds(50);
                options.ImmediateIntervalDelta = TimeSpan.FromMilliseconds(10);
                options.RedeliveryLimit = redeliveryLimit;
                options.RedeliveryMinInterval = TimeSpan.FromMilliseconds(10);
                options.RedeliveryMaxInterval = TimeSpan.FromMilliseconds(50);
                options.RedeliveryIntervalDelta = TimeSpan.FromMilliseconds(10);
            })
            .AddMassTransitTestHarness(bus =>
            {
                bus.AddEventBusOutbox<FixturesDbContext>(new EventBusOutboxOptions());
                DependencyInjection.ConfigureBus(bus);
                bus.AddConsumer<CreateTestVenueConsumer, EventBusOutboxConsumerDefinition<CreateTestVenueConsumer, FixturesDbContext>>();

                // The consumer outbox delivers the command after the transaction commits, bypassing the harness send
                // observer, so the test receives it on the Location queue as the Location service would.
                bus.AddHandler<GeocodeVenueIntegrationCommand>((ConsumeContext<GeocodeVenueIntegrationCommand> _) => Task.CompletedTask)
                    .Endpoint(endpoint => endpoint.Name = LocationQueues.GeocodeVenue);

                bus.AddDelayedMessageScheduler();
                bus.UsingInMemory((context, inMemory) =>
                {
                    inMemory.UseDelayedMessageScheduler();
                    inMemory.ConfigureEventBusSerialization();
                    inMemory.ConfigureEndpoints(context);
                });
            })
            .BuildServiceProvider(validateScopes: true);

        await _provider.InitializeDatabaseAsync();

        _harness = _provider.GetRequiredService<ITestHarness>();
        await _harness.Start();
    }

    private async Task SaveAsync(Venue venue)
    {
        await using var scope = _provider!.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();

        db.Venues.Add(venue);
        await db.SaveChangesAsync();
    }

    private async Task SendDomainEventAsync<TDomainEvent>(string queueName, TDomainEvent domainEvent)
        where TDomainEvent : class, IDomainEvent
    {
        var endpoint = await _harness.Bus.GetSendEndpoint(new Uri($"queue:{queueName}"));

        await endpoint.Send(domainEvent, context => context.MessageId = domainEvent.EventId);
    }
}

public sealed record CreateTestVenue(string Name);

/// <summary>
/// Creates a venue in the scope of a consumer with the Entity Framework outbox, so its domain event goes to that outbox.
/// </summary>
public sealed class CreateTestVenueConsumer(FixturesDbContext db) : IConsumer<CreateTestVenue>
{
    public async Task Consume(ConsumeContext<CreateTestVenue> context)
    {
        db.Venues.Add(Venue.CreateManually(context.Message.Name, Address.Create(null, "Warsaw", "Poland").Value).Value);
        await db.SaveChangesAsync(context.CancellationToken);
    }
}
