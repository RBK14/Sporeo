// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Sporeo.BuildingBlocks.Application.Messaging.DomainEvents;
using Sporeo.BuildingBlocks.Application.Messaging;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Application.Venues.EventHandlers;
using Sporeo.Fixtures.Domain.Venues.Events;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Location.Messaging.Contracts.Commands;

namespace Sporeo.Fixtures.Application.Tests.Venues.EventHandlers;

public sealed class VenueGeocodingEventHandlersTests
{
    private readonly IVenueRepository _repository = Substitute.For<IVenueRepository>();
    private readonly IEventBus _eventBus = Substitute.For<IEventBus>();
    private readonly VenueId _venueId = VenueId.New();

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Handle_ShouldSendGeocodingCommandWithTheRequestedCachedMissBehaviour(bool ignoreCachedMiss)
    {
        ArrangeInput(new VenueGeocodingInput("National Stadium", "Main St 1", "Warsaw", "Poland", HasCoordinates: false));

        await Handler().Handle(Notification(ignoreCachedMiss), CancellationToken.None);

        await _eventBus.Received(1).SendAsync(
            Arg.Is<GeocodeVenueIntegrationCommand>(command =>
                command.VenueId == _venueId.Value
                && command.Name == "National Stadium"
                && command.Street == "Main St 1"
                && command.City == "Warsaw"
                && command.Country == "Poland"
                && command.IgnoreCachedMiss == ignoreCachedMiss),
            Arg.Any<Guid>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldUseDomainEventIdAsMessageId()
    {
        ArrangeInput(new VenueGeocodingInput("National Stadium", null, "Warsaw", "Poland", HasCoordinates: false));
        var first = Notification(ignoreCachedMiss: false);
        var retry = Notification(ignoreCachedMiss: true);

        await Handler().Handle(first, CancellationToken.None);
        await Handler().Handle(retry, CancellationToken.None);

        // A stable identifier lets the Location service recognize a command resent by a redelivery.
        await _eventBus.Received(1).SendAsync(
            Arg.Any<GeocodeVenueIntegrationCommand>(), first.DomainEvent.EventId, Arg.Any<CancellationToken>());
        await _eventBus.Received(1).SendAsync(
            Arg.Any<GeocodeVenueIntegrationCommand>(), retry.DomainEvent.EventId, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Handle_WhenVenueHasCoordinates_ShouldNotSendCommand(bool ignoreCachedMiss)
    {
        ArrangeInput(new VenueGeocodingInput("National Stadium", null, "Warsaw", "Poland", HasCoordinates: true));

        await Handler().Handle(Notification(ignoreCachedMiss), CancellationToken.None);

        await _eventBus.DidNotReceiveWithAnyArgs().SendAsync<GeocodeVenueIntegrationCommand>(default!, default, default);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Handle_WhenVenueIsGone_ShouldNotSendCommand(bool ignoreCachedMiss)
    {
        ArrangeInput(null);

        var handle = () => Handler().Handle(Notification(ignoreCachedMiss), CancellationToken.None);

        await handle.Should().NotThrowAsync();
        await _eventBus.DidNotReceiveWithAnyArgs().SendAsync<GeocodeVenueIntegrationCommand>(default!, default, default);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Handle_WhenSendFails_ShouldThrowSoTheEventIsRedelivered(bool ignoreCachedMiss)
    {
        ArrangeInput(new VenueGeocodingInput("National Stadium", null, "Warsaw", "Poland", HasCoordinates: false));
        _eventBus.SendAsync(Arg.Any<GeocodeVenueIntegrationCommand>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Broker unreachable"));

        var handle = () => Handler().Handle(Notification(ignoreCachedMiss), CancellationToken.None);

        await handle.Should().ThrowAsync<InvalidOperationException>();
    }

    private void ArrangeInput(VenueGeocodingInput? input) =>
        _repository.GetGeocodingInputAsync(_venueId, Arg.Any<CancellationToken>()).Returns(input);

    private VenueGeocodingRequestedDomainEventHandler Handler() =>
        new(_repository, _eventBus, NullLogger<VenueGeocodingRequestedDomainEventHandler>.Instance);

    private DomainEventNotification<VenueGeocodingRequestedDomainEvent> Notification(bool ignoreCachedMiss) =>
        new(new VenueGeocodingRequestedDomainEvent(_venueId, ignoreCachedMiss));
}
