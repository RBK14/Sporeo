// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Location.Core.Geocoding.Abstractions;
using Sporeo.Location.Messaging.Contracts.Commands;
using Sporeo.Location.Messaging.Contracts.Events;
using Sporeo.Location.Core.Common;
using Sporeo.Location.Core.Geocoding.Model;
using Sporeo.Location.Infrastructure.Messaging;
using Errors = Sporeo.Location.Core.Common.Errors;

namespace Sporeo.Location.Infrastructure.Tests.Messaging;

public sealed class GeocodeVenueConsumerTests : IAsyncLifetime
{
    private readonly IGeocodingService _geocoding = Substitute.For<IGeocodingService>();
    private readonly Guid _venueId = Guid.NewGuid();
    private ServiceProvider _provider = null!;
    private ITestHarness _harness = null!;

    public async Task InitializeAsync()
    {
        _provider = new ServiceCollection()
            .AddLogging()
            .AddSingleton(_geocoding)
            .AddMassTransitTestHarness(bus => bus.AddConsumer<GeocodeVenueConsumer>())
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
    public async Task Consume_WhenLocationIsResolved_ShouldPublishVenueGeocoded()
    {
        var address = GeocodingAddress.TryCreate("Main St 1", "Warsaw", "Poland")!;
        ArrangeGeocoding(Result.Success(new GeocodedLocation(Coordinates.Create(52.2, 21.0).Value, address)));

        await SendCommandAsync();

        (await _harness.Published.Any<VenueGeocodedIntegrationEvent>(message =>
                message.Context.Message == new VenueGeocodedIntegrationEvent(_venueId, 52.2, 21.0, "Main St 1", "Warsaw", "Poland")))
            .Should().BeTrue();
        (await _harness.Published.Any<VenueGeocodingFailedIntegrationEvent>()).Should().BeFalse();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Consume_ShouldPassCommandToGeocodingService(bool ignoreCachedMiss)
    {
        ArrangeGeocoding(Result.Failure<GeocodedLocation>(Errors.Geocoding.NotFound));

        await SendCommandAsync(ignoreCachedMiss);

        (await _harness.Consumed.Any<GeocodeVenueIntegrationCommand>()).Should().BeTrue();
        await _geocoding.Received(1).GetVenueLocationAsync(
            "National Stadium",
            null,
            "Warsaw",
            "Poland",
            ignoreCachedMiss,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Consume_WhenLocationIsNotFound_ShouldPublishNotFoundWithoutRetrying()
    {
        ArrangeGeocoding(Result.Failure<GeocodedLocation>(Errors.Geocoding.NotFound));

        await SendCommandAsync();

        (await _harness.Published.Any<VenueGeocodingFailedIntegrationEvent>(message =>
                message.Context.Message == new VenueGeocodingFailedIntegrationEvent(
                    _venueId,
                    GeocodingFailureReason.NotFound,
                    Errors.Geocoding.NotFound.Code)))
            .Should().BeTrue();
        (await _harness.Published.Any<Fault<GeocodeVenueIntegrationCommand>>()).Should().BeFalse();
    }

    [Fact]
    public async Task Consume_WhenLocationIsImprecise_ShouldPublishNotFoundWithImpreciseErrorCodeWithoutRetrying()
    {
        ArrangeGeocoding(Result.Failure<GeocodedLocation>(Errors.Geocoding.Imprecise));

        await SendCommandAsync();

        (await _harness.Published.Any<VenueGeocodingFailedIntegrationEvent>(message =>
                message.Context.Message == new VenueGeocodingFailedIntegrationEvent(
                    _venueId,
                    GeocodingFailureReason.NotFound,
                    "Geocoding.Imprecise")))
            .Should().BeTrue();
        (await _harness.Published.Any<Fault<GeocodeVenueIntegrationCommand>>()).Should().BeFalse();
    }

    [Fact]
    public async Task Consume_WhenProviderAnswerCannotBeParsed_ShouldPublishFailed()
    {
        ArrangeGeocoding(Result.Failure<GeocodedLocation>(Errors.Geocoding.ParseError));

        await SendCommandAsync();

        (await _harness.Published.Any<VenueGeocodingFailedIntegrationEvent>(message =>
                message.Context.Message.Reason == GeocodingFailureReason.Failed
                && message.Context.Message.ErrorCode == Errors.Geocoding.ParseError.Code))
            .Should().BeTrue();
    }

    [Theory]
    [InlineData("Geocoding.HttpError")]
    [InlineData("Geocoding.RateLimited")]
    [InlineData("Geocoding.Exception")]
    public async Task Consume_WhenFailureIsTransient_ShouldFaultSoTheCommandIsRetried(string errorCode)
    {
        ArrangeGeocoding(Result.Failure<GeocodedLocation>(new Error(errorCode, "Transient failure.")));

        await SendCommandAsync();

        (await _harness.Published.Any<Fault<GeocodeVenueIntegrationCommand>>(message =>
                message.Context.Message.Exceptions.Any(exception =>
                    exception.ExceptionType == typeof(GeocodingTransientException).FullName)))
            .Should().BeTrue();
        (await _harness.Published.Any<VenueGeocodingFailedIntegrationEvent>()).Should().BeFalse();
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

    private Task SendCommandAsync(bool ignoreCachedMiss = false) =>
        _harness.Bus.Publish(new GeocodeVenueIntegrationCommand(
            _venueId,
            "National Stadium",
            Street: null,
            City: "Warsaw",
            Country: "Poland",
            ignoreCachedMiss));
}
