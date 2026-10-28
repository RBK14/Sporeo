using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Quartz;
using Sporeo.Fixtures.Application.Catalogs.Refresh;
using Sporeo.Fixtures.Worker.Jobs.Catalogs;
using Sporeo.Fixtures.Worker.Messaging.Catalogs;

namespace Sporeo.Fixtures.Worker.Tests.Messaging.Catalogs;

public sealed class CatalogRefreshRequestedConsumerTests : IAsyncLifetime
{
    private readonly IScheduler _scheduler = Substitute.For<IScheduler>();
    private ServiceProvider _provider = null!;
    private ITestHarness _harness = null!;

    public async Task InitializeAsync()
    {
        var schedulerFactory = Substitute.For<ISchedulerFactory>();
        schedulerFactory.GetScheduler(Arg.Any<CancellationToken>()).Returns(_scheduler);

        _provider = new ServiceCollection()
            .AddLogging()
            .AddSingleton(schedulerFactory)
            .AddMassTransitTestHarness(bus => bus.AddConsumer<CatalogRefreshRequestedConsumer>())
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
    public async Task Consume_ShouldFireTheRefreshJobInManualMode()
    {
        await _harness.Bus.Publish(new CatalogRefreshRequestedMessage(Guid.NewGuid(), DateTimeOffset.UtcNow));

        (await _harness.GetConsumerHarness<CatalogRefreshRequestedConsumer>().Consumed.Any<CatalogRefreshRequestedMessage>())
            .Should().BeTrue();
        await _scheduler.Received(1).TriggerJob(
            CatalogRefreshJob.Key,
            Arg.Is<JobDataMap>(data => data.GetString(CatalogRefreshJob.ModeKey) == nameof(CatalogRefreshMode.Manual)),
            Arg.Any<CancellationToken>());
    }
}
