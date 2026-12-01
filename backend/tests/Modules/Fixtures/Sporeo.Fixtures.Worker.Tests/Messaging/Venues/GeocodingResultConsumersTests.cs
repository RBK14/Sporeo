// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Venues.Commands.ApplyVenueGeocodingResult;
using Sporeo.Fixtures.Domain.Venues.Enums;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Fixtures.Worker.Messaging.Venues;
using Sporeo.Location.Messaging.Contracts.Commands;
using Sporeo.Location.Messaging.Contracts.Events;
using AppErrors = Sporeo.Fixtures.Application.Common.Errors;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;

namespace Sporeo.Fixtures.Worker.Tests.Messaging.Venues;

public sealed class GeocodingResultConsumersTests : IAsyncLifetime
{
    private readonly ISender _sender = Substitute.For<ISender>();
    private readonly Guid _venueId = Guid.NewGuid();
    private ServiceProvider _provider = null!;
    private ITestHarness _harness = null!;

    public async Task InitializeAsync()
    {
        _sender.Send(Arg.Any<ApplyVenueGeocodingResultCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        _provider = new ServiceCollection()
            .AddLogging()
            .AddSingleton(_sender)
            .AddMassTransitTestHarness(bus =>
            {
                bus.AddConsumer<VenueGeocodedConsumer>();
                bus.AddConsumer<VenueGeocodingFailedConsumer>();
                bus.AddConsumer<GeocodeVenueFaultConsumer>();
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
    public async Task VenueGeocoded_ShouldApplyLocation()
    {
        await _harness.Bus.Publish(new VenueGeocodedIntegrationEvent(_venueId, 52.2, 21.0, "Main St 1", "Warsaw", "Poland"));

        (await _harness.GetConsumerHarness<VenueGeocodedConsumer>().Consumed.Any<VenueGeocodedIntegrationEvent>())
            .Should().BeTrue();
        await _sender.Received(1).Send(
            Arg.Is<ApplyVenueGeocodingResultCommand>(command =>
                command.VenueId == VenueId.FromValue(_venueId)
                && command.Failure == null
                && command.Location == new GeocodedVenueLocation(52.2, 21.0, "Main St 1", "Warsaw", "Poland")),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(GeocodingFailureReason.NotFound, GeocodingStatus.NotFound)]
    [InlineData(GeocodingFailureReason.Failed, GeocodingStatus.Failed)]
    public async Task VenueGeocodingFailed_ShouldRecordFailure(GeocodingFailureReason reason, GeocodingStatus expectedStatus)
    {
        await _harness.Bus.Publish(new VenueGeocodingFailedIntegrationEvent(_venueId, reason, "Geocoding.Error"));

        (await _harness.GetConsumerHarness<VenueGeocodingFailedConsumer>().Consumed.Any<VenueGeocodingFailedIntegrationEvent>())
            .Should().BeTrue();
        await _sender.Received(1).Send(
            Arg.Is<ApplyVenueGeocodingResultCommand>(command =>
                command.VenueId == VenueId.FromValue(_venueId)
                && command.Location == null
                && command.Failure == new GeocodingFailure(expectedStatus, "Geocoding.Error")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GeocodeVenueFault_ShouldRecordFailedGeocoding()
    {
        var command = new GeocodeVenueIntegrationCommand(_venueId, "National Stadium", null, "Warsaw", "Poland", false);

        await _harness.Bus.Publish<Fault<GeocodeVenueIntegrationCommand>>(new
        {
            Message = command,
            Exceptions = Array.Empty<ExceptionInfo>()
        });

        (await _harness.GetConsumerHarness<GeocodeVenueFaultConsumer>().Consumed.Any<Fault<GeocodeVenueIntegrationCommand>>())
            .Should().BeTrue();
        await _sender.Received(1).Send(
            Arg.Is<ApplyVenueGeocodingResultCommand>(applied =>
                applied.VenueId == VenueId.FromValue(_venueId)
                && applied.Failure == new GeocodingFailure(
                    GeocodingStatus.Failed,
                    GeocodeVenueFaultConsumer.RetriesExhaustedErrorCode)),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task VenueGeocoded_WhenVenueIsBusy_ShouldFaultSoTheMessageIsRetried()
    {
        _sender.Send(Arg.Any<ApplyVenueGeocodingResultCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(AppErrors.Locking.ResourceBusy));

        await _harness.Bus.Publish(new VenueGeocodedIntegrationEvent(_venueId, 52.2, 21.0, null, null, null));

        (await _harness.Published.Any<Fault<VenueGeocodedIntegrationEvent>>()).Should().BeTrue();
    }

    [Fact]
    public async Task VenueGeocoded_WhenVenueIsGone_ShouldAcknowledgeWithoutFault()
    {
        _sender.Send(Arg.Any<ApplyVenueGeocodingResultCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(DomainErrors.Venue.NotFound(VenueId.FromValue(_venueId))));

        await _harness.Bus.Publish(new VenueGeocodedIntegrationEvent(_venueId, 52.2, 21.0, null, null, null));

        (await _harness.GetConsumerHarness<VenueGeocodedConsumer>().Consumed.Any<VenueGeocodedIntegrationEvent>())
            .Should().BeTrue();
        (await _harness.Published.Any<Fault<VenueGeocodedIntegrationEvent>>()).Should().BeFalse();
    }
}
