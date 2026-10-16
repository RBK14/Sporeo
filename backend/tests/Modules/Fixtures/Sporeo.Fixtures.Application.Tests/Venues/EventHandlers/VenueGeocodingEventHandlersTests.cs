using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Sporeo.BuildingBlocks.Application.Messaging.DomainEvents;
using Sporeo.BuildingBlocks.Application.Messaging.EventBus;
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

    [Fact]
    public async Task VenueCreated_ShouldSendGeocodingCommandUsingCachedMisses()
    {
        ArrangeInput(new VenueGeocodingInput("National Stadium", "Main St 1", "Warsaw", "Poland", HasCoordinates: false));

        await CreatedHandler().Handle(CreatedNotification(), CancellationToken.None);

        await _eventBus.Received(1).SendAsync(
            Arg.Is<GeocodeVenueIntegrationCommand>(command =>
                command.VenueId == _venueId.Value
                && command.Name == "National Stadium"
                && command.Street == "Main St 1"
                && command.City == "Warsaw"
                && command.Country == "Poland"
                && !command.IgnoreCachedMiss),
            Arg.Any<Guid>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GeocodingRequested_ShouldSendGeocodingCommandBypassingCachedMisses()
    {
        ArrangeInput(new VenueGeocodingInput("National Stadium", null, "Warsaw", "Poland", HasCoordinates: false));

        await RequestedHandler().Handle(RequestedNotification(), CancellationToken.None);

        await _eventBus.Received(1).SendAsync(
            Arg.Is<GeocodeVenueIntegrationCommand>(command => command.VenueId == _venueId.Value && command.IgnoreCachedMiss),
            Arg.Any<Guid>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task BothHandlers_ShouldUseDomainEventIdAsMessageId()
    {
        ArrangeInput(new VenueGeocodingInput("National Stadium", null, "Warsaw", "Poland", HasCoordinates: false));
        var created = CreatedNotification();
        var requested = RequestedNotification();

        await CreatedHandler().Handle(created, CancellationToken.None);
        await RequestedHandler().Handle(requested, CancellationToken.None);

        // A stable identifier lets the Location service recognize a command resent by an outbox retry.
        await _eventBus.Received(1).SendAsync(
            Arg.Any<GeocodeVenueIntegrationCommand>(), created.DomainEvent.EventId, Arg.Any<CancellationToken>());
        await _eventBus.Received(1).SendAsync(
            Arg.Any<GeocodeVenueIntegrationCommand>(), requested.DomainEvent.EventId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task BothHandlers_WhenVenueHasCoordinates_ShouldNotSendCommand()
    {
        ArrangeInput(new VenueGeocodingInput("National Stadium", null, "Warsaw", "Poland", HasCoordinates: true));

        await CreatedHandler().Handle(CreatedNotification(), CancellationToken.None);
        await RequestedHandler().Handle(RequestedNotification(), CancellationToken.None);

        await _eventBus.DidNotReceiveWithAnyArgs().SendAsync<GeocodeVenueIntegrationCommand>(default!, default, default);
    }

    [Fact]
    public async Task BothHandlers_WhenVenueIsGone_ShouldNotSendCommand()
    {
        ArrangeInput(null);

        var created = () => CreatedHandler().Handle(CreatedNotification(), CancellationToken.None);
        var requested = () => RequestedHandler().Handle(RequestedNotification(), CancellationToken.None);

        await created.Should().NotThrowAsync();
        await requested.Should().NotThrowAsync();
        await _eventBus.DidNotReceiveWithAnyArgs().SendAsync<GeocodeVenueIntegrationCommand>(default!, default, default);
    }

    [Fact]
    public async Task BothHandlers_WhenBrokerIsUnavailable_ShouldThrowSoTheOutboxRetries()
    {
        ArrangeInput(new VenueGeocodingInput("National Stadium", null, "Warsaw", "Poland", HasCoordinates: false));
        _eventBus.SendAsync(Arg.Any<GeocodeVenueIntegrationCommand>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Broker unreachable"));

        var created = () => CreatedHandler().Handle(CreatedNotification(), CancellationToken.None);
        var requested = () => RequestedHandler().Handle(RequestedNotification(), CancellationToken.None);

        await created.Should().ThrowAsync<InvalidOperationException>();
        await requested.Should().ThrowAsync<InvalidOperationException>();
    }

    private void ArrangeInput(VenueGeocodingInput? input) =>
        _repository.GetGeocodingInputAsync(_venueId, Arg.Any<CancellationToken>()).Returns(input);

    private VenueCreatedDomainEventHandler CreatedHandler() =>
        new(_repository, _eventBus, NullLogger<VenueCreatedDomainEventHandler>.Instance);

    private VenueGeocodingRequestedDomainEventHandler RequestedHandler() =>
        new(_repository, _eventBus, NullLogger<VenueGeocodingRequestedDomainEventHandler>.Instance);

    private DomainEventNotification<VenueCreatedDomainEvent> CreatedNotification() =>
        new(new VenueCreatedDomainEvent(_venueId));

    private DomainEventNotification<VenueGeocodingRequestedDomainEvent> RequestedNotification() =>
        new(new VenueGeocodingRequestedDomainEvent(_venueId));
}
