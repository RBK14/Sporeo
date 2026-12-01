// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.DomainEvents;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Serialization;

namespace Sporeo.BuildingBlocks.Infrastructure.Tests.Messaging.DomainEvents;

/// <summary>
/// Saves aggregates through a context with the interceptor, sending to an in-memory bus instead of an outbox, so the
/// tests see what the context would add to the outbox.
/// </summary>
public sealed class DomainEventOutboxInterceptorTests : IAsyncLifetime
{
    private const string QueueName = "tests-test-aggregate-created";

    private ServiceProvider _provider = null!;
    private ITestHarness _harness = null!;

    public async Task InitializeAsync()
    {
        var databaseName = Guid.NewGuid().ToString();

        _provider = new ServiceCollection()
            .AddScoped<DomainEventOutboxInterceptor>()
            .Configure<EventBusCommandRouteOptions>(routes => routes.Map<TestAggregateCreatedDomainEvent>(QueueName))
            .AddDbContext<TestDomainDbContext>((sp, options) => options
                .UseInMemoryDatabase(databaseName)
                .AddInterceptors(sp.GetRequiredService<DomainEventOutboxInterceptor>()))
            .AddMassTransitTestHarness(bus =>
            {
                bus.AddConsumer<SaveTestAggregateConsumer>();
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
    public async Task SaveChangesAsync_WithDomainEvent_ShouldSendItToItsQueueWithTheEventIdAsMessageId()
    {
        var aggregate = TestAggregate.Create(id => new TestAggregateCreatedDomainEvent(id));
        var domainEvent = aggregate.DomainEvents.OfType<TestAggregateCreatedDomainEvent>().Single();

        await SaveAsync(aggregate);

        (await _harness.Sent.Any<TestAggregateCreatedDomainEvent>()).Should().BeTrue();
        var sent = _harness.Sent.Select<TestAggregateCreatedDomainEvent>().Should().ContainSingle().Subject;
        sent.Context.MessageId.Should().Be(domainEvent.EventId);
        sent.Context.DestinationAddress!.AbsolutePath.Should().EndWith(QueueName);
        sent.Context.Message.Should().Be(domainEvent);
        aggregate.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public async Task SaveChangesAsync_WithUnmappedDomainEvent_ShouldFailWithoutSaving()
    {
        var aggregate = TestAggregate.Create(id => new UnmappedDomainEvent(id));

        var act = () => SaveAsync(aggregate);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage($"*{nameof(UnmappedDomainEvent)}*");
        await using var scope = _provider.CreateAsyncScope();
        (await scope.ServiceProvider.GetRequiredService<TestDomainDbContext>().Aggregates.AnyAsync()).Should().BeFalse();
    }

    [Fact]
    public async Task SaveChanges_WithPendingDomainEvents_ShouldFailInsteadOfDroppingThem()
    {
        var aggregate = TestAggregate.Create(id => new TestAggregateCreatedDomainEvent(id));
        await using var scope = _provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TestDomainDbContext>();
        db.Aggregates.Add(aggregate);

        var act = () => db.SaveChanges();

        act.Should().Throw<InvalidOperationException>().WithMessage("*SaveChangesAsync*");
        aggregate.DomainEvents.Should().ContainSingle();
    }

    [Fact]
    public async Task SaveChanges_WithoutDomainEvents_ShouldSave()
    {
        var aggregate = TestAggregate.Create();
        await using var scope = _provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TestDomainDbContext>();
        db.Aggregates.Add(aggregate);

        db.SaveChanges().Should().Be(1);
        (await _harness.Sent.Any<TestAggregateCreatedDomainEvent>()).Should().BeFalse();
    }

    [Fact]
    public async Task SaveChangesAsync_InConsumerWithoutOutbox_ShouldFailInsteadOfSendingBeforeTheSave()
    {
        var aggregateId = Guid.NewGuid();

        await _harness.Bus.Publish(new SaveTestAggregate(aggregateId, WithDomainEvent: true));

        (await _harness.Published.Any<Fault<SaveTestAggregate>>()).Should().BeTrue();
        var fault = _harness.Published.Select<Fault<SaveTestAggregate>>().Single().Context.Message;
        fault.Exceptions.Should().ContainSingle()
            .Which.ExceptionType.Should().Be(typeof(InvalidOperationException).FullName);
        (await _harness.Sent.Any<TestAggregateCreatedDomainEvent>()).Should().BeFalse();
        await using var scope = _provider.CreateAsyncScope();
        (await scope.ServiceProvider.GetRequiredService<TestDomainDbContext>().Aggregates
            .AnyAsync(aggregate => aggregate.Id == aggregateId)).Should().BeFalse();
    }

    [Fact]
    public async Task SaveChangesAsync_InConsumerWithoutOutboxAndWithoutDomainEvents_ShouldSave()
    {
        var aggregateId = Guid.NewGuid();

        await _harness.Bus.Publish(new SaveTestAggregate(aggregateId, WithDomainEvent: false));

        (await _harness.Consumed.Any<SaveTestAggregate>()).Should().BeTrue();
        await _harness.InactivityTask;
        (await _harness.Published.Any<Fault<SaveTestAggregate>>()).Should().BeFalse();
        await using var scope = _provider.CreateAsyncScope();
        (await scope.ServiceProvider.GetRequiredService<TestDomainDbContext>().Aggregates
            .AnyAsync(aggregate => aggregate.Id == aggregateId)).Should().BeTrue();
    }

    private async Task SaveAsync(TestAggregate aggregate)
    {
        await using var scope = _provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TestDomainDbContext>();

        db.Aggregates.Add(aggregate);
        await db.SaveChangesAsync();
    }
}
