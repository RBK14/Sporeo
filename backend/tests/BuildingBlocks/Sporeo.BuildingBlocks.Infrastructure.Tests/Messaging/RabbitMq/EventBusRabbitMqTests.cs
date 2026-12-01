// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Collections.Concurrent;
using FluentAssertions;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Sporeo.BuildingBlocks.Application.Messaging;
using Sporeo.BuildingBlocks.Infrastructure.Messaging;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.Postgres;
using Sporeo.Testing.Postgres;
using Sporeo.Testing.RabbitMq;

namespace Sporeo.BuildingBlocks.Infrastructure.Tests.Messaging.RabbitMq;

/// <summary>
/// Runs the production composition of the event bus, <c>AddBuildingBlocksEventBus&lt;TDbContext&gt;</c> with the
/// Entity Framework outbox and inbox, over a real RabbitMQ broker and a real PostgreSQL database, which the in-memory
/// test harness cannot replace: the bus outbox delivery, the topology on the broker and the delayed message exchange.
/// </summary>
/// <remarks>
/// Every message is sent once, by the outbox only: a test that also sent it itself would race the delivery on the
/// lock of the inbox row (40001).
/// </remarks>
[Collection(EventBusRabbitMqCollection.Name)]
public sealed class EventBusRabbitMqTests : IAsyncLifetime
{
    private const string DatabaseName = "sporeo_building_blocks_event_bus_rabbitmq_tests";
    private const string EndpointPrefix = "building-blocks-tests";
    private const int FailedDeliveries = 2;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    private readonly ConsumerProbe _probe = new();
    private ServiceProvider? _provider;
    private IHostedService[] _hostedServices = [];

    public async Task InitializeAsync()
    {
        var databaseConnectionString = await PostgresTestDatabase.PrepareDatabaseAsync(DatabaseName);
        var brokerConnectionString = await RabbitMqTestBroker.GetConnectionStringAsync();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [RabbitMqTestBroker.ConnectionStringKey] = brokerConnectionString,
                // No in-memory retries, so every further attempt is a delayed redelivery through the broker.
                ["EventBus:Retry:ImmediateRetryLimit"] = "0",
                ["EventBus:Retry:RedeliveryLimit"] = (FailedDeliveries + 1).ToString(),
                ["EventBus:Retry:RedeliveryMinInterval"] = "00:00:00.200",
                ["EventBus:Retry:RedeliveryMaxInterval"] = "00:00:01",
                ["EventBus:Retry:RedeliveryIntervalDelta"] = "00:00:00.100"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(_probe);
        services.AddDbContext<TestOutboxDbContext>(options => options.UsePostgres(databaseConnectionString));
        services.AddBuildingBlocksEventBus<TestOutboxDbContext>(configuration, EndpointPrefix, bus =>
        {
            bus.AddConsumer<DeliveredMessageConsumer, EventBusOutboxConsumerDefinition<DeliveredMessageConsumer, TestOutboxDbContext>>();
            bus.AddConsumer<RedeliveredMessageConsumer, EventBusOutboxConsumerDefinition<RedeliveredMessageConsumer, TestOutboxDbContext>>();
        });
        // Bound queues before the first publish: otherwise the broker could drop a message no queue is bound for yet.
        services.Configure<MassTransitHostOptions>(options =>
        {
            options.WaitUntilStarted = true;
            options.StartTimeout = Timeout;
            options.StopTimeout = Timeout;
        });

        _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        // The database starts empty, so the outbox and inbox tables exist and hold no state of an earlier run.
        await using (var scope = _provider.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<TestOutboxDbContext>().Database.EnsureCreatedAsync();
        }

        // The bus, the bus outbox delivery and the inbox cleanup, as the host of a service would start them.
        _hostedServices = _provider.GetServices<IHostedService>().ToArray();
        foreach (var hostedService in _hostedServices)
        {
            await hostedService.StartAsync(CancellationToken.None);
        }
    }

    public async Task DisposeAsync()
    {
        if (_provider is null)
            return;

        foreach (var hostedService in Enumerable.Reverse(_hostedServices))
        {
            await hostedService.StopAsync(CancellationToken.None);
        }

        await _provider.DisposeAsync();
    }

    [Fact]
    public async Task PublishThroughTheOutbox_ShouldDeliverTheMessageThroughRabbitMqToTheConsumer()
    {
        var message = new DeliveredMessage(Guid.NewGuid());
        var messageId = Guid.NewGuid();

        await PublishThroughTheOutboxAsync(message, messageId);

        await WaitUntilAsync(() => _probe.Consumed.ContainsKey(message.Id));
        var consumed = _probe.Consumed[message.Id];
        consumed.MessageId.Should().Be(messageId);
        consumed.RedeliveryCount.Should().Be(0);
        _probe.AttemptsOf(message.Id).Should().Be(1);
    }

    [Fact]
    public async Task ConsumerFailingTheFirstDeliveries_ShouldBeRedeliveredThroughTheDelayedExchangeUntilItSucceeds()
    {
        var message = new RedeliveredMessage(Guid.NewGuid());

        await PublishThroughTheOutboxAsync(message, Guid.NewGuid());

        await WaitUntilAsync(() => _probe.Consumed.ContainsKey(message.Id));
        // Without in-memory retries, each attempt after a failure came back from the broker after its delay.
        _probe.Consumed[message.Id].RedeliveryCount.Should().Be(FailedDeliveries);
        _probe.AttemptsOf(message.Id).Should().Be(FailedDeliveries + 1);
    }

    private async Task PublishThroughTheOutboxAsync<TMessage>(TMessage message, Guid messageId)
        where TMessage : class
    {
        await using var scope = _provider!.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TestOutboxDbContext>();

        await scope.ServiceProvider.GetRequiredService<IEventBus>().PublishAsync(message, messageId);
        await dbContext.SaveChangesAsync();
    }

    private async Task WaitUntilAsync(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow + Timeout;
        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException($"The condition was not met within {Timeout}. Attempts: {_probe.Describe()}.");

            await Task.Delay(TimeSpan.FromMilliseconds(100));
        }
    }

    public sealed record DeliveredMessage(Guid Id);

    public sealed record RedeliveredMessage(Guid Id);

    public sealed record Consumption(Guid? MessageId, int RedeliveryCount);

    /// <summary>
    /// Records the attempts and the successful consumption of every message, shared by the consumers of a test class.
    /// </summary>
    public sealed class ConsumerProbe
    {
        private readonly ConcurrentDictionary<Guid, int> _attempts = new();

        public ConcurrentDictionary<Guid, Consumption> Consumed { get; } = new();

        public int RecordAttempt(Guid id) => _attempts.AddOrUpdate(id, 1, (_, attempts) => attempts + 1);

        public int AttemptsOf(Guid id) => _attempts.GetValueOrDefault(id);

        public string Describe() =>
            _attempts.IsEmpty ? "none" : string.Join(", ", _attempts.Select(attempt => $"{attempt.Key}: {attempt.Value}"));
    }

    public sealed class DeliveredMessageConsumer(ConsumerProbe probe) : IConsumer<DeliveredMessage>
    {
        public Task Consume(ConsumeContext<DeliveredMessage> context)
        {
            probe.RecordAttempt(context.Message.Id);
            probe.Consumed[context.Message.Id] = new Consumption(context.MessageId, context.GetRedeliveryCount());

            return Task.CompletedTask;
        }
    }

    public sealed class RedeliveredMessageConsumer(ConsumerProbe probe) : IConsumer<RedeliveredMessage>
    {
        public Task Consume(ConsumeContext<RedeliveredMessage> context)
        {
            var attempt = probe.RecordAttempt(context.Message.Id);
            if (attempt <= FailedDeliveries)
                throw new InvalidOperationException($"Attempt {attempt} fails on purpose.");

            probe.Consumed[context.Message.Id] = new Consumption(context.MessageId, context.GetRedeliveryCount());

            return Task.CompletedTask;
        }
    }
}
