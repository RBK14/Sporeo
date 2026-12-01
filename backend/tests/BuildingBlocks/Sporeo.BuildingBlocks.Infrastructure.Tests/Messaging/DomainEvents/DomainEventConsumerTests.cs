// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Application.Messaging.DomainEvents;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.DomainEvents;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Serialization;

namespace Sporeo.BuildingBlocks.Infrastructure.Tests.Messaging.DomainEvents;

public sealed class DomainEventConsumerTests : IAsyncLifetime
{
    private readonly RecordingHandler _handler = new();
    private ServiceProvider _provider = null!;
    private ITestHarness _harness = null!;

    public async Task InitializeAsync()
    {
        _provider = new ServiceCollection()
            .AddSingleton<INotificationHandler<DomainEventNotification<TestAggregateCreatedDomainEvent>>>(_handler)
            // Only the publisher: the assembly of the notification has no handlers, the recording instance above is one.
            .AddMediatR(configuration => configuration.RegisterServicesFromAssembly(typeof(DomainEventNotification<>).Assembly))
            .AddMassTransitTestHarness(bus =>
            {
                bus.AddConsumer<DomainEventConsumer<TestAggregateCreatedDomainEvent>>();
                bus.UsingInMemory((context, inMemory) =>
                {
                    inMemory.ConfigureEventBusSerialization();
                    inMemory.ConfigureEndpoints(context);
                });
            })
            .BuildServiceProvider(validateScopes: true);

        _harness = _provider.GetRequiredService<ITestHarness>();
        await _harness.Start();
    }

    public async Task DisposeAsync()
    {
        await _harness.Stop();
        await _provider.DisposeAsync();
    }

    [Fact]
    public async Task Consume_ShouldHandTheDeserializedEventToItsHandlers()
    {
        // The event crosses the in-memory transport serialized, as it would through the outbox and the broker.
        var domainEvent = new TestAggregateCreatedDomainEvent(TestAggregateId.New());

        await _harness.Bus.Publish(domainEvent);

        (await _harness.GetConsumerHarness<DomainEventConsumer<TestAggregateCreatedDomainEvent>>()
            .Consumed.Any<TestAggregateCreatedDomainEvent>()).Should().BeTrue();
        _handler.Received.Should().ContainSingle().Which.Should().Be(domainEvent);
    }

    [Fact]
    public async Task Consume_WhenHandlerFails_ShouldFaultSoTheEventIsRetried()
    {
        _handler.Failure = new InvalidOperationException("Handler failed.");

        await _harness.Bus.Publish(new TestAggregateCreatedDomainEvent(TestAggregateId.New()));

        (await _harness.Published.Any<Fault<TestAggregateCreatedDomainEvent>>()).Should().BeTrue();
    }

    private sealed class RecordingHandler
        : INotificationHandler<DomainEventNotification<TestAggregateCreatedDomainEvent>>
    {
        public List<TestAggregateCreatedDomainEvent> Received { get; } = [];

        public Exception? Failure { get; set; }

        public Task Handle(
            DomainEventNotification<TestAggregateCreatedDomainEvent> notification,
            CancellationToken cancellationToken)
        {
            if (Failure is not null)
                throw Failure;

            Received.Add(notification.DomainEvent);
            return Task.CompletedTask;
        }
    }
}
