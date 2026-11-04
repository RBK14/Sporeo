using FluentAssertions;
using NSubstitute;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Venues.Commands.ApplyVenueGeocodingResult;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.Enums;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using AppErrors = Sporeo.Fixtures.Application.Common.Errors;
using DomainErrors = Sporeo.Fixtures.Domain.Common.Errors;

namespace Sporeo.Fixtures.Application.Tests.Venues.Commands;

public sealed class ApplyVenueGeocodingResultCommandHandlerTests
{
    private readonly IVenueRepository _repository = Substitute.For<IVenueRepository>();
    private readonly IAggregateLock _aggregateLock = Substitute.For<IAggregateLock>();

    public ApplyVenueGeocodingResultCommandHandlerTests()
    {
        _aggregateLock.AcquireVenuesAsync(Arg.Any<IEnumerable<VenueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());
    }

    [Fact]
    public async Task Handle_WithLocation_ShouldResolveCoordinates()
    {
        var venue = ArrangeVenue(CreateVenueWithoutCoordinates());

        var result = await Handle(Resolved(venue.Id));

        result.IsSuccess.Should().BeTrue();
        venue.Coordinates.Should().Be(Coordinates.Create(52.2, 21.0).Value);
        venue.GeocodingStatus.Should().Be(GeocodingStatus.Resolved);
        venue.LastGeocodingAttemptOn.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_WithLocationAndCountry_ShouldUseGeocodedAddress()
    {
        var venue = ArrangeVenue(CreateVenueWithoutCoordinates());

        await Handle(Resolved(venue.Id, street: "Other St 2", city: "Warsaw", country: "Poland"));

        venue.Address.Should().Be(Address.Create("Other St 2", "Warsaw", "Poland").Value);
    }

    [Fact]
    public async Task Handle_WithLocationWithoutCountry_ShouldKeepCurrentAddress()
    {
        var venue = ArrangeVenue(CreateVenueWithoutCoordinates());
        var address = venue.Address;

        await Handle(Resolved(venue.Id, street: "Other St 2", city: "Warsaw", country: null));

        venue.Address.Should().Be(address);
    }

    [Fact]
    public async Task Handle_ForManuallyCreatedVenue_ShouldResolveLocationAndKeepAddress()
    {
        var address = Address.Create("Main St 1", "Warsaw", "Poland").Value;
        var venue = ArrangeVenue(Venue.CreateManually("National Stadium", address).Value);

        var result = await Handle(Resolved(venue.Id, street: "Other St 2", city: "Warsaw", country: "Poland"));

        result.IsSuccess.Should().BeTrue();
        venue.Coordinates.Should().Be(Coordinates.Create(52.2, 21.0).Value);
        venue.Address.Should().Be(address);
    }

    [Fact]
    public async Task Handle_WhenCoordinatesAlreadySet_ShouldKeepThem()
    {
        var venue = ArrangeVenue(CreateVenueWithoutCoordinates());
        var manualCoordinates = Coordinates.Create(50.0, 19.9).Value;
        venue.SetLocationManually(venue.Address, manualCoordinates);

        var result = await Handle(Resolved(venue.Id));

        result.IsSuccess.Should().BeTrue();
        venue.Coordinates.Should().Be(manualCoordinates);
        venue.LastGeocodingAttemptOn.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WhenSameLocationIsAppliedTwice_ShouldKeepFirstResult()
    {
        var venue = ArrangeVenue(CreateVenueWithoutCoordinates());

        await Handle(Resolved(venue.Id));
        var attemptOn = venue.LastGeocodingAttemptOn;
        var result = await Handle(Resolved(venue.Id));

        // A duplicated message must not change a venue that already stores the result.
        result.IsSuccess.Should().BeTrue();
        venue.LastGeocodingAttemptOn.Should().Be(attemptOn);
    }

    [Theory]
    [InlineData(GeocodingStatus.NotFound, "Geocoding.NotFound")]
    [InlineData(GeocodingStatus.Failed, "Geocoding.RetriesExhausted")]
    public async Task Handle_WithFailure_ShouldRecordStatus(GeocodingStatus status, string errorCode)
    {
        var venue = ArrangeVenue(CreateVenueWithoutCoordinates());

        var result = await Handle(new ApplyVenueGeocodingResultCommand(venue.Id, null, new GeocodingFailure(status, errorCode)));

        result.IsSuccess.Should().BeTrue();
        venue.Coordinates.Should().BeNull();
        venue.GeocodingStatus.Should().Be(status);
        venue.GeocodingErrorCode.Should().Be(errorCode);
        venue.LastGeocodingAttemptOn.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_WithFailureForVenueWithCoordinates_ShouldNotMarkItFailed()
    {
        var venue = ArrangeVenue(CreateVenueWithoutCoordinates());
        await Handle(Resolved(venue.Id));

        var result = await Handle(new ApplyVenueGeocodingResultCommand(
            venue.Id,
            null,
            new GeocodingFailure(GeocodingStatus.Failed, "Geocoding.RetriesExhausted")));

        // A late failure, for example from an earlier attempt, must not override a resolved venue.
        result.IsSuccess.Should().BeTrue();
        venue.GeocodingStatus.Should().Be(GeocodingStatus.Resolved);
    }

    [Fact]
    public async Task Handle_ShouldLockVenueBeforeLoadingIt()
    {
        var venue = ArrangeVenue(CreateVenueWithoutCoordinates());

        await Handle(Resolved(venue.Id));

        Received.InOrder(() =>
        {
            _aggregateLock.AcquireVenuesAsync(
                Arg.Is<IEnumerable<VenueId>>(ids => ids.Single() == venue.Id),
                LockPurpose.Synchronization,
                Arg.Any<CancellationToken>());
            _repository.GetByIdAsync(venue.Id, Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task Handle_WhenVenueIsLocked_ShouldReturnResourceBusy()
    {
        var venue = ArrangeVenue(CreateVenueWithoutCoordinates());
        _aggregateLock.AcquireVenuesAsync(Arg.Any<IEnumerable<VenueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(AppErrors.Locking.ResourceBusy));

        var result = await Handle(Resolved(venue.Id));

        result.Error.Should().Be(AppErrors.Locking.ResourceBusy);
        venue.Coordinates.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WhenVenueDoesNotExist_ShouldReturnNotFound()
    {
        var venueId = VenueId.New();

        var result = await Handle(Resolved(venueId));

        result.Error.Should().Be(DomainErrors.Venue.NotFound(venueId));
    }

    private static Venue CreateVenueWithoutCoordinates() =>
        Venue.CreateFromProvider(
            "National Stadium",
            TestProviders.Ref("1", "thesportsdb"),
            Address.Create(null, "Warsaw", "Poland").Value).Value;

    private static ApplyVenueGeocodingResultCommand Resolved(
        VenueId venueId,
        string? street = null,
        string? city = null,
        string? country = null) =>
        new(venueId, new GeocodedVenueLocation(52.2, 21.0, street, city, country), Failure: null);

    private Venue ArrangeVenue(Venue venue)
    {
        _repository.GetByIdAsync(venue.Id, Arg.Any<CancellationToken>()).Returns(venue);
        return venue;
    }

    private Task<Result> Handle(ApplyVenueGeocodingResultCommand command) =>
        new ApplyVenueGeocodingResultCommandHandler(_repository, _aggregateLock).Handle(command, CancellationToken.None);
}
