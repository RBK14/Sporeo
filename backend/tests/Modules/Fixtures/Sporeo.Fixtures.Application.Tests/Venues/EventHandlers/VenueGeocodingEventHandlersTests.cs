using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Sporeo.BuildingBlocks.Application.Messaging.DomainEvents;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Venues.Commands.EnrichVenueLocation;
using Sporeo.Fixtures.Application.Venues.EventHandlers;
using Sporeo.Fixtures.Domain.Venues.Events;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using AppErrors = Sporeo.Fixtures.Application.Common.Errors;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;

namespace Sporeo.Fixtures.Application.Tests.Venues.EventHandlers;

public sealed class VenueGeocodingEventHandlersTests
{
    private readonly ISender _sender = Substitute.For<ISender>();
    private readonly VenueId _venueId = VenueId.New();

    [Fact]
    public async Task VenueCreated_ShouldGeocodeUsingCachedMisses()
    {
        ArrangeEnrichResult(Result.Success());

        await CreatedHandler().Handle(CreatedNotification(), CancellationToken.None);

        await _sender.Received(1).Send(
            Arg.Is<EnrichVenueLocationCommand>(command => command.VenueId == _venueId && !command.IgnoreCachedMiss),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GeocodingRequested_ShouldBypassCachedMisses()
    {
        ArrangeEnrichResult(Result.Success());

        await RequestedHandler().Handle(RequestedNotification(), CancellationToken.None);

        await _sender.Received(1).Send(
            Arg.Is<EnrichVenueLocationCommand>(command => command.VenueId == _venueId && command.IgnoreCachedMiss),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task VenueCreated_WhenVenueIsBusy_ShouldThrowSoTheOutboxRetries()
    {
        ArrangeEnrichResult(Result.Failure(AppErrors.Locking.ResourceBusy));

        var act = () => CreatedHandler().Handle(CreatedNotification(), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*Locking.ResourceBusy*");
    }

    [Fact]
    public async Task GeocodingRequested_WhenVenueIsBusy_ShouldThrowSoTheOutboxRetries()
    {
        ArrangeEnrichResult(Result.Failure(AppErrors.Locking.ResourceBusy));

        var act = () => RequestedHandler().Handle(RequestedNotification(), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*Locking.ResourceBusy*");
    }

    [Fact]
    public async Task BothHandlers_WhenVenueIsGone_ShouldOnlyLog()
    {
        ArrangeEnrichResult(Result.Failure(DomainErrors.Venue.NotFound(_venueId)));

        var created = () => CreatedHandler().Handle(CreatedNotification(), CancellationToken.None);
        var requested = () => RequestedHandler().Handle(RequestedNotification(), CancellationToken.None);

        await created.Should().NotThrowAsync();
        await requested.Should().NotThrowAsync();
    }

    private void ArrangeEnrichResult(Result result) =>
        _sender.Send(Arg.Any<EnrichVenueLocationCommand>(), Arg.Any<CancellationToken>()).Returns(result);

    private VenueCreatedDomainEventHandler CreatedHandler() =>
        new(_sender, NullLogger<VenueCreatedDomainEventHandler>.Instance);

    private VenueGeocodingRequestedDomainEventHandler RequestedHandler() =>
        new(_sender, NullLogger<VenueGeocodingRequestedDomainEventHandler>.Instance);

    private DomainEventNotification<VenueCreatedDomainEvent> CreatedNotification() =>
        new(new VenueCreatedDomainEvent(_venueId));

    private DomainEventNotification<VenueGeocodingRequestedDomainEvent> RequestedNotification() =>
        new(new VenueGeocodingRequestedDomainEvent(_venueId));
}
