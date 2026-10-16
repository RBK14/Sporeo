using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Sporeo.BuildingBlocks.Application.Messaging.DomainEvents;
using Sporeo.BuildingBlocks.Domain.Events;
using Sporeo.BuildingBlocks.Domain.Time;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Outbox.Abstractions;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Outbox.Configuration;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Outbox.Models;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Outbox.Processing;

namespace Sporeo.Fixtures.Application.Tests.Messaging;

public sealed class OutboxProcessorTests
{
    private const string TypeKey = "test-event";
    private const string OtherTypeKey = "other-test-event";

    private readonly IOutboxStore _store = Substitute.For<IOutboxStore>();
    private readonly IOutboxMessageDispatcher _dispatcher = Substitute.For<IOutboxMessageDispatcher>();
    private readonly OutboxOptions _options = new() { MaxRetries = 5, DependencyUnavailableDeferralSeconds = 60 };

    [Fact]
    public async Task ProcessOutboxMessagesAsync_WhenADependencyIsUnavailable_ShouldDeferTheRestOfTheBatchWithoutSpendingRetries()
    {
        var (first, failing, rest) = (CreateMessage(), CreateMessage(), CreateMessage());
        StoreReturns(first, failing, rest);
        DispatchThrowsFor(failing, new DependencyUnavailableException("Provider", "down"));

        var result = await CreateProcessor().ProcessOutboxMessagesAsync();

        result.Should().Be(new OutboxProcessingResult(Processed: 1, DeadLettered: 0, Retried: 1, Deferred: 1));
        first.Status.Should().Be(OutboxMessageStatus.Processed);
        failing.Status.Should().Be(OutboxMessageStatus.Pending);
        failing.RetryCount.Should().Be(1);
        rest.Status.Should().Be(OutboxMessageStatus.Pending);
        rest.RetryCount.Should().Be(0);
        rest.NextAttempt.Should().BeCloseTo(SystemTimeProvider.Now.AddSeconds(60), TimeSpan.FromSeconds(10));
        rest.Error.Should().Contain("Provider");
        await _dispatcher.Received(2).DispatchAsync(Arg.Any<IDomainEvent>(), Arg.Any<Type>(), Arg.Any<CancellationToken>());
        await _store.Received(1).CommitChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ProcessOutboxMessagesAsync_WhenADependencyIsUnavailable_ShouldStillProcessEventsOfOtherTypes()
    {
        var (failing, otherType, sameType) = (CreateMessage(), CreateMessage(OtherTypeKey), CreateMessage());
        StoreReturns(failing, otherType, sameType);
        DispatchThrowsFor(failing, new DependencyUnavailableException("Provider", "down"));

        var result = await CreateProcessor().ProcessOutboxMessagesAsync();

        result.Should().Be(new OutboxProcessingResult(Processed: 1, DeadLettered: 0, Retried: 1, Deferred: 1));
        otherType.Status.Should().Be(OutboxMessageStatus.Processed);
        sameType.Status.Should().Be(OutboxMessageStatus.Pending);
        sameType.RetryCount.Should().Be(0);
        sameType.NextAttempt.Should().BeCloseTo(SystemTimeProvider.Now.AddSeconds(60), TimeSpan.FromSeconds(10));
        await _dispatcher.Received(2).DispatchAsync(Arg.Any<IDomainEvent>(), Arg.Any<Type>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ProcessOutboxMessagesAsync_WhenTheHandlerSuppliesRetryAfter_ShouldDeferTheRestForThatLong()
    {
        var (failing, rest) = (CreateMessage(), CreateMessage());
        StoreReturns(failing, rest);
        DispatchThrowsFor(failing, new DependencyUnavailableException("Provider", "down", TimeSpan.FromMinutes(10)));

        await CreateProcessor().ProcessOutboxMessagesAsync();

        rest.NextAttempt.Should().BeCloseTo(SystemTimeProvider.Now.AddMinutes(10), TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task ProcessOutboxMessagesAsync_WhenAHandlerFailsOtherwise_ShouldContinueWithTheBatch()
    {
        var (failing, rest) = (CreateMessage(), CreateMessage());
        StoreReturns(failing, rest);
        DispatchThrowsFor(failing, new InvalidOperationException("boom"));

        var result = await CreateProcessor().ProcessOutboxMessagesAsync();

        result.Should().Be(new OutboxProcessingResult(Processed: 1, DeadLettered: 0, Retried: 1, Deferred: 0));
        rest.Status.Should().Be(OutboxMessageStatus.Processed);
    }

    private OutboxProcessor CreateProcessor()
    {
        var registry = Substitute.For<IDomainEventTypeRegistry>();
        registry.TryResolve(Arg.Any<string>(), out Arg.Any<Type>())
            .Returns(call =>
            {
                call[1] = typeof(TestEvent);
                return true;
            });

        return new OutboxProcessor(
            _store,
            registry,
            _dispatcher,
            Options.Create(_options),
            NullLogger<OutboxProcessor>.Instance);
    }

    private void StoreReturns(params OutboxMessage[] messages) =>
        _store.GetUnprocessedMessagesAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(messages);

    private void DispatchThrowsFor(OutboxMessage message, Exception exception) =>
        _dispatcher.DispatchAsync(
                Arg.Is<IDomainEvent>(domainEvent => domainEvent.EventId == message.Id),
                Arg.Any<Type>(),
                Arg.Any<CancellationToken>())
            .ThrowsAsync(exception);

    private static OutboxMessage CreateMessage(string typeKey = TypeKey)
    {
        var domainEvent = new TestEvent(Guid.NewGuid(), SystemTimeProvider.Now);
        var message = new OutboxMessage(domainEvent.EventId, typeKey, JsonSerializer.Serialize(domainEvent), domainEvent.OccurredOn);
        message.MarkAsProcessing(SystemTimeProvider.Now.AddMinutes(5));

        return message;
    }

    private sealed record TestEvent(Guid EventId, DateTimeOffset OccurredOn) : IDomainEvent;
}
