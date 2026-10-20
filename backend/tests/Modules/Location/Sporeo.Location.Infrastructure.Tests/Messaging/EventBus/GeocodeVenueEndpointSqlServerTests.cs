using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.EventBus;
using Sporeo.Location.Infrastructure.Persistence;
using Sporeo.Location.Core.Geocoding.Abstractions;
using Sporeo.Location.Messaging.Contracts;
using Sporeo.Location.Messaging.Contracts.Commands;
using Sporeo.Location.Messaging.Contracts.Events;
using Sporeo.Location.Core.Model;
using Sporeo.Location.Infrastructure.Tests.Infrastructure;
using Errors = Sporeo.Location.Core.Common.Errors;
using Sporeo.Testing.SqlServer;

namespace Sporeo.Location.Infrastructure.Tests.Messaging.EventBus;

/// <summary>
/// Runs the geocoding consumer with its production endpoint configuration: the Entity Framework inbox and outbox
/// on SQL Server and the shared retry policy with short intervals.
/// </summary>
[Collection(LocationSqlServerCollection.Name)]
public sealed class GeocodeVenueEndpointSqlServerTests : IAsyncLifetime
{
    private const string DatabaseName = "Sporeo_Location_EventBus_Tests";
    private const int ImmediateRetryLimit = 3;

    private readonly IGeocodingService _geocoding = Substitute.For<IGeocodingService>();
    private readonly GeocodeVenueIntegrationCommand _command = new(
        Guid.NewGuid(),
        "National Stadium",
        Street: null,
        City: "Warsaw",
        Country: "Poland",
        IgnoreCachedMiss: false);

    private ServiceProvider? _provider;
    private ITestHarness _harness = null!;

    public async Task InitializeAsync()
    {
        await SqlServerTestDatabase.EnsureAvailableAsync();
        await SqlServerTestDatabase.RecreateDatabaseAsync(DatabaseName);
    }

    public async Task DisposeAsync()
    {
        if (_provider is null)
            return;

        await _harness.Stop();
        await _provider.DisposeAsync();
    }

    [Fact]
    public async Task Command_SentTwiceWithSameMessageId_ShouldBeGeocodedAndPublishedOnce()
    {
        await StartBusAsync(redeliveryLimit: 1);
        ArrangeGeocoding(Result.Success(new GeocodedLocation(Coordinates.Create(52.2, 21.0).Value, Address: null)));
        var messageId = NewId.NextGuid();

        await SendCommandAsync(messageId);
        (await _harness.Consumed.Any<VenueGeocodedIntegrationEvent>()).Should().BeTrue();

        await SendCommandAsync(messageId);
        await _harness.InactivityTask;

        await ShouldHaveGeocodedTimes(1);
        _harness.Consumed.Select<VenueGeocodedIntegrationEvent>().Should().ContainSingle();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task Command_WhenRateLimited_ShouldSkipImmediateRetriesAndFaultAfterRedeliveries(int redeliveryLimit)
    {
        await StartBusAsync(redeliveryLimit);
        ArrangeGeocoding(Result.Failure<GeocodedLocation>(Errors.Geocoding.RateLimited));

        await SendCommandAsync(NewId.NextGuid());

        (await _harness.Published.Any<Fault<GeocodeVenueIntegrationCommand>>()).Should().BeTrue();
        await ShouldHaveGeocodedTimes(redeliveryLimit + 1);
        (await _harness.Published.Any<VenueGeocodingFailedIntegrationEvent>()).Should().BeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task Command_WhenProviderIsUnreachable_ShouldRetryEveryDeliveryAndThenFault(int redeliveryLimit)
    {
        await StartBusAsync(redeliveryLimit);
        ArrangeGeocoding(Result.Failure<GeocodedLocation>(Errors.Geocoding.HttpError));

        await SendCommandAsync(NewId.NextGuid());

        (await _harness.Published.Any<Fault<GeocodeVenueIntegrationCommand>>()).Should().BeTrue();
        await ShouldHaveGeocodedTimes((ImmediateRetryLimit + 1) * (redeliveryLimit + 1));
        (await _harness.Published.Any<VenueGeocodingFailedIntegrationEvent>()).Should().BeFalse();
    }

    private async Task StartBusAsync(int redeliveryLimit)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:location-db"] = SqlServerTestDatabase.CreateConnectionString(DatabaseName)
            })
            .Build();

        _provider = new ServiceCollection()
            .AddLogging()
            .AddSingleton(_geocoding)
            .AddDatabase(configuration)
            .Configure<EventBusRetryOptions>(options =>
            {
                options.ImmediateRetryLimit = ImmediateRetryLimit;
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
                bus.AddEventBusOutbox<LocationDbContext>(new EventBusOutboxOptions());
                DependencyInjection.AddConsumers(bus);

                // The outbox delivers the outcome after the transaction commits, bypassing the harness publish observer,
                // so the test observes it as a subscriber would.
                bus.AddHandler<VenueGeocodedIntegrationEvent>(
                    (ConsumeContext<VenueGeocodedIntegrationEvent> _) => Task.CompletedTask);

                bus.AddDelayedMessageScheduler();
                bus.UsingInMemory((context, inMemory) =>
                {
                    inMemory.UseDelayedMessageScheduler();
                    inMemory.ConfigureEndpoints(context);
                });
            })
            .BuildServiceProvider(validateScopes: true);

        await _provider.InitializeDatabaseAsync();

        _harness = _provider.GetRequiredService<ITestHarness>();
        await _harness.Start();
    }

    private void ArrangeGeocoding(Result<GeocodedLocation> result) =>
        _geocoding.GetVenueLocationAsync(
                Arg.Any<string>(),
                Arg.Any<string?>(),
                Arg.Any<string?>(),
                Arg.Any<string?>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(result);

    private async Task SendCommandAsync(Guid messageId)
    {
        var endpoint = await _harness.Bus.GetSendEndpoint(new Uri($"queue:{LocationQueues.GeocodeVenue}"));

        await endpoint.Send(_command, context => context.MessageId = messageId);
    }

    private Task ShouldHaveGeocodedTimes(int count) =>
        _geocoding.Received(count).GetVenueLocationAsync(
            _command.Name,
            _command.Street,
            _command.City,
            _command.Country,
            _command.IgnoreCachedMiss,
            Arg.Any<CancellationToken>());
}
