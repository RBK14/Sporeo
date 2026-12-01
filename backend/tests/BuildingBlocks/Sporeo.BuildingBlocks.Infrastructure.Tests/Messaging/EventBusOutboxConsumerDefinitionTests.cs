// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;
using Sporeo.BuildingBlocks.Infrastructure.Messaging;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.Postgres;

namespace Sporeo.BuildingBlocks.Infrastructure.Tests.Messaging;

/// <summary>
/// Reads the filters of the consumer endpoint from the bus probe, in the order a message passes them.
/// The retry policy adds two <c>retry</c> filters: the delayed redelivery and the in-memory retry.
/// </summary>
public sealed partial class EventBusOutboxConsumerDefinitionTests
{
    private static readonly string[] RetryFilters = ["delayedMessageRedelivery", "retry", "retry"];

    [Fact]
    public async Task OutboxDefinition_ShouldAddTheOutboxInsideTheRetries()
    {
        // Each attempt then runs in a transaction of its own; the other way round, a retry would reuse a failed one.
        var filters = await GetConsumerEndpointFiltersAsync<
            EventBusOutboxConsumerDefinition<TestConsumer, TestOutboxDbContext>>();

        filters.Should().ContainInConsecutiveOrder([.. RetryFilters, "outbox"]);
    }

    [Fact]
    public async Task DerivedOutboxDefinition_ShouldKeepTheOrder()
    {
        var filters = await GetConsumerEndpointFiltersAsync<DerivedDefinition>();

        filters.Should().ContainInConsecutiveOrder([.. RetryFilters, "outbox"]);
    }

    [Fact]
    public async Task RetryOnlyDefinition_ShouldAddRetriesWithoutOutbox()
    {
        var filters = await GetConsumerEndpointFiltersAsync<EventBusConsumerDefinition<TestConsumer>>();

        filters.Should().ContainInConsecutiveOrder(RetryFilters);
        filters.Should().NotContain("outbox");
    }

    private static async Task<IReadOnlyList<string>> GetConsumerEndpointFiltersAsync<TDefinition>()
        where TDefinition : class, IConsumerDefinition<TestConsumer>
    {
        await using var provider = new ServiceCollection()
            .AddLogging()
            .AddOptions<EventBusRetryOptions>().Services
            .AddDbContext<TestOutboxDbContext>(options => options.UsePostgres(TestOutboxDbContext.ConnectionString))
            .AddMassTransitTestHarness(bus =>
            {
                bus.AddEventBusOutbox<TestOutboxDbContext>(new EventBusOutboxOptions());
                bus.AddConsumer<TestConsumer, TDefinition>();
                bus.AddDelayedMessageScheduler();
                bus.UsingInMemory((context, inMemory) =>
                {
                    inMemory.UseDelayedMessageScheduler();
                    inMemory.ConfigureEndpoints(context);
                });
            })
            .BuildServiceProvider();

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        try
        {
            var probe = JsonSerializer.Serialize(harness.Bus.GetProbeResult());

            // The consumer endpoint ends with the consumer itself; the filters before it are its pipe.
            var endpoint = probe[..probe.IndexOf(nameof(TestConsumer), StringComparison.Ordinal)];

            return FilterTypeRegex().Matches(endpoint).Select(match => match.Groups[1].Value).ToList();
        }
        finally
        {
            await harness.Stop();
        }
    }

    [GeneratedRegex("\"filterType\":\"([^\"]+)\"")]
    private static partial Regex FilterTypeRegex();

    public sealed record TestMessage;

    public sealed class TestConsumer : IConsumer<TestMessage>
    {
        public Task Consume(ConsumeContext<TestMessage> context) => Task.CompletedTask;
    }

    public sealed class DerivedDefinition(IOptions<EventBusRetryOptions> retryOptions)
        : EventBusOutboxConsumerDefinition<TestConsumer, TestOutboxDbContext>(retryOptions)
    {
        protected override void ConfigureEndpoint(IReceiveEndpointConfigurator endpointConfigurator) =>
            endpointConfigurator.ConcurrentMessageLimit = 1;

        protected override void ConfigureImmediateRetry(IRetryConfigurator retry) =>
            retry.Ignore<InvalidOperationException>();
    }
}
