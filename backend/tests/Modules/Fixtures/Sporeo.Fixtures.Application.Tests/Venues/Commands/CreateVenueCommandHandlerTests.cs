// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using NSubstitute;
using Sporeo.Fixtures.Application.Venues.Commands.CreateVenue;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.Enums;
using Sporeo.Fixtures.Domain.Venues.Events;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Tests.Venues.Commands;

public sealed class CreateVenueCommandHandlerTests
{
    private readonly IVenueRepository _venueRepository = Substitute.For<IVenueRepository>();

    [Fact]
    public async Task Handle_WithLocation_ShouldAddManualVenueWithoutGeocoding()
    {
        Venue? added = null;
        _venueRepository.Add(Arg.Do<Venue>(venue => added = venue));

        var result = await Handler().Handle(
            new CreateVenueCommand("National Stadium", "Main St 1", "Warsaw", "Poland", 52.2, 21.0),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        added.Should().NotBeNull();
        added!.Id.Should().Be(result.Value);
        added.Name.Should().Be("National Stadium");
        added.Address.Should().Be(Address.Create("Main St 1", "Warsaw", "Poland").Value);
        added.Coordinates.Should().Be(Coordinates.Create(52.2, 21.0).Value);
        added.GeocodingStatus.Should().Be(GeocodingStatus.Resolved);
        added.IsManuallyEdited.Should().BeTrue();
        added.ExternalProviderKey.Should().BeNull();
        added.DomainEvents.Should().NotContain(domainEvent => domainEvent is VenueGeocodingRequestedDomainEvent);
    }

    [Fact]
    public async Task Handle_WithoutCoordinates_ShouldRequestGeocoding()
    {
        Venue? added = null;
        _venueRepository.Add(Arg.Do<Venue>(venue => added = venue));

        var result = await Handler().Handle(
            new CreateVenueCommand("National Stadium", null, "Warsaw", "Poland", null, null),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        added!.Coordinates.Should().BeNull();
        added.GeocodingStatus.Should().Be(GeocodingStatus.Pending);
        added.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<VenueGeocodingRequestedDomainEvent>()
            .Which.IgnoreCachedMiss.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_WithoutCountry_ShouldCreateVenueWithoutAddress()
    {
        Venue? added = null;
        _venueRepository.Add(Arg.Do<Venue>(venue => added = venue));

        var result = await Handler().Handle(
            new CreateVenueCommand("Local Pitch", null, null, null, null, null),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        added!.Address.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WithInvalidLatitude_ShouldFailWithoutAddingVenue()
    {
        var result = await Handler().Handle(
            new CreateVenueCommand("National Stadium", null, null, null, 91, 21.0),
            CancellationToken.None);

        result.Error.Should().Be(Errors.Venue.Coordinates.InvalidLatitude);
        _venueRepository.DidNotReceiveWithAnyArgs().Add(default!);
    }

    [Fact]
    public async Task Handle_WithEmptyName_ShouldFailWithoutAddingVenue()
    {
        var result = await Handler().Handle(
            new CreateVenueCommand(" ", null, null, null, null, null),
            CancellationToken.None);

        result.Error.Should().Be(Errors.Venue.EmptyName);
        _venueRepository.DidNotReceiveWithAnyArgs().Add(default!);
    }

    private CreateVenueCommandHandler Handler() => new(_venueRepository);
}
