using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Venues.Commands.ApplyVenueGeocodingResult;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Application.Venues.Commands.EnrichVenueLocation;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.Enums;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Location.Core.Geocoding.Abstractions;
using Sporeo.Location.Core.Model;
using Coordinates = Sporeo.Fixtures.Domain.Venues.ValueObjects.Coordinates;
using Errors = Sporeo.Location.Core.Common.Errors;
using GeoCoordinates = Sporeo.Location.Core.Model.Coordinates;

namespace Sporeo.Fixtures.Application.Tests.Venues.Commands;

public sealed class EnrichVenueLocationCommandHandlerTests
{
    private readonly IVenueRepository _repository = Substitute.For<IVenueRepository>();
    private readonly IGeocodingService _geocoding = Substitute.For<IGeocodingService>();
    private readonly ICatalogLock _catalogLock = Substitute.For<ICatalogLock>();
    private readonly ISender _scopedSender = Substitute.For<ISender>();
    private readonly IServiceScopeFactory _scopeFactory;

    public EnrichVenueLocationCommandHandlerTests()
    {
        _catalogLock.AcquireVenuesAsync(Arg.Any<IEnumerable<VenueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        // The result is stored by a nested transactional command; run its real handler so the whole flow is covered.
        var applyHandler = new ApplyVenueGeocodingResultCommandHandler(_repository, _catalogLock);
        _scopedSender.Send(Arg.Any<ApplyVenueGeocodingResultCommand>(), Arg.Any<CancellationToken>())
            .Returns(call => applyHandler.Handle(call.Arg<ApplyVenueGeocodingResultCommand>(), CancellationToken.None));

        // The handler must resolve the sender from a scope of its own, not receive the caller's one.
        _scopeFactory = new ServiceCollection()
            .AddScoped(_ => _scopedSender)
            .BuildServiceProvider()
            .GetRequiredService<IServiceScopeFactory>();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Handle_ShouldPassCachedMissPolicyToGeocodingService(bool ignoreCachedMiss)
    {
        var venue = CreateVenueWithoutCoordinates();
        var handler = CreateHandler(venue, Result.Failure<GeocodedLocation>(Errors.Geocoding.NotFound));

        await handler.Handle(new EnrichVenueLocationCommand(venue.Id, ignoreCachedMiss), CancellationToken.None);

        await _geocoding.Received(1).GetVenueLocationAsync(
            Arg.Any<string>(),
            Arg.Any<string?>(),
            Arg.Any<string?>(),
            Arg.Any<string?>(),
            ignoreCachedMiss,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ShouldStoreResultThroughSenderOfItsOwnScope()
    {
        var venue = CreateVenueWithoutCoordinates();
        var handler = CreateHandler(venue, Result.Success(new GeocodedLocation(GeoCoordinates.Create(52.2, 21.0).Value, null)));

        await handler.Handle(new EnrichVenueLocationCommand(venue.Id), CancellationToken.None);

        await _scopedSender.Received(1).Send(
            Arg.Is<ApplyVenueGeocodingResultCommand>(command => command.VenueId == venue.Id && command.Location != null),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenGeocodingFailsTechnically_ShouldRecordFailedStatusAndSucceed()
    {
        var venue = CreateVenueWithoutCoordinates();
        var handler = CreateHandler(venue, Result.Failure<GeocodedLocation>(Errors.Geocoding.HttpError));

        var result = await handler.Handle(new EnrichVenueLocationCommand(venue.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        venue.Coordinates.Should().BeNull();
        venue.GeocodingStatus.Should().Be(GeocodingStatus.Failed);
        venue.GeocodingErrorCode.Should().Be(Errors.Geocoding.HttpError.Code);
        venue.LastGeocodingAttemptOn.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_WhenLocationNotFound_ShouldRecordNotFoundStatus()
    {
        var venue = CreateVenueWithoutCoordinates();
        var handler = CreateHandler(venue, Result.Failure<GeocodedLocation>(Errors.Geocoding.NotFound));

        var result = await handler.Handle(new EnrichVenueLocationCommand(venue.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        venue.GeocodingStatus.Should().Be(GeocodingStatus.NotFound);
        venue.GeocodingErrorCode.Should().Be(Errors.Geocoding.NotFound.Code);
    }

    [Fact]
    public async Task Handle_WhenGeocodingSucceeds_ShouldResolveLocation()
    {
        var venue = CreateVenueWithoutCoordinates();
        var coordinates = Coordinates.Create(52.2, 21.0).Value;
        var handler = CreateHandler(venue, Result.Success(new GeocodedLocation(GeoCoordinates.Create(coordinates.Latitude, coordinates.Longitude).Value, null)));

        var result = await handler.Handle(new EnrichVenueLocationCommand(venue.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        venue.Coordinates.Should().Be(coordinates);
        venue.GeocodingStatus.Should().Be(GeocodingStatus.Resolved);
        venue.LastGeocodingAttemptOn.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_ShouldStoreResultUnderVenueLockAfterGeocoding()
    {
        var venue = CreateVenueWithoutCoordinates();
        var coordinates = Coordinates.Create(52.2, 21.0).Value;
        var handler = CreateHandler(venue, Result.Success(new GeocodedLocation(GeoCoordinates.Create(coordinates.Latitude, coordinates.Longitude).Value, null)));

        await handler.Handle(new EnrichVenueLocationCommand(venue.Id), CancellationToken.None);

        Received.InOrder(() =>
        {
            _geocoding.GetVenueLocationAsync(
                Arg.Any<string>(),
                Arg.Any<string?>(),
                Arg.Any<string?>(),
                Arg.Any<string?>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>());
            _catalogLock.AcquireVenuesAsync(
                Arg.Is<IEnumerable<VenueId>>(ids => ids.Single() == venue.Id),
                LockPurpose.Synchronization,
                Arg.Any<CancellationToken>());
            _repository.GetByIdAsync(venue.Id, Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task Handle_WhenCoordinatesWereSetDuringGeocoding_ShouldKeepThem()
    {
        var venue = CreateVenueWithoutCoordinates();
        var manualCoordinates = Coordinates.Create(50.0, 19.9).Value;
        var geocodedCoordinates = GeoCoordinates.Create(52.2, 21.0).Value;
        var handler = CreateHandler(venue, Result.Success(new GeocodedLocation(geocodedCoordinates, null)));

        // An administrator stores coordinates while the geocoding call is running.
        _geocoding.When(service => service.GetVenueLocationAsync(
                Arg.Any<string>(),
                Arg.Any<string?>(),
                Arg.Any<string?>(),
                Arg.Any<string?>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>()))
            .Do(_ => venue.SetLocationManually(venue.Address, manualCoordinates));

        var result = await handler.Handle(new EnrichVenueLocationCommand(venue.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        venue.Coordinates.Should().Be(manualCoordinates);
        venue.LastGeocodingAttemptOn.Should().BeNull();
    }

    [Fact]
    public async Task Handle_ForManuallyCreatedVenue_ShouldResolveLocationAndKeepAddress()
    {
        var address = Address.Create("Main St 1", "Warsaw", "Poland").Value;
        var venue = Venue.CreateManually("National Stadium", address).Value;
        var coordinates = Coordinates.Create(52.2, 21.0).Value;
        var geocodedAddress = GeocodingAddress.Create("Other St 2", "Warsaw", "Poland").Value;
        var handler = CreateHandler(venue, Result.Success(new GeocodedLocation(GeoCoordinates.Create(coordinates.Latitude, coordinates.Longitude).Value, geocodedAddress)));

        var result = await handler.Handle(new EnrichVenueLocationCommand(venue.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        venue.Coordinates.Should().Be(coordinates);
        venue.Address.Should().Be(address);
        venue.GeocodingStatus.Should().Be(GeocodingStatus.Resolved);
    }

    [Fact]
    public async Task Handle_WhenCoordinatesAlreadyPresent_ShouldSucceedWithoutGeocoding()
    {
        var coordinates = Coordinates.Create(52.2, 21.0).Value;
        var venue = Venue.CreateFromProvider(
            "National Stadium",
            TestProviders.Ref("1", "thesportsdb"),
            Address.Create(null, "Warsaw", "Poland").Value,
            coordinates).Value;
        var handler = CreateHandler(venue, Result.Failure<GeocodedLocation>(Errors.Geocoding.HttpError));

        var result = await handler.Handle(new EnrichVenueLocationCommand(venue.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _geocoding.DidNotReceiveWithAnyArgs()
            .GetVenueLocationAsync(default!, default, default, default, default, default);
        await _catalogLock.DidNotReceiveWithAnyArgs().AcquireVenuesAsync(default!, default, default);
    }

    [Fact]
    public async Task Handle_WhenVenueDoesNotExist_ShouldReturnNotFound()
    {
        var venueId = VenueId.New();
        var handler = new EnrichVenueLocationCommandHandler(
            _repository,
            _geocoding,
            _scopeFactory,
            NullLogger<EnrichVenueLocationCommandHandler>.Instance);

        var result = await handler.Handle(new EnrichVenueLocationCommand(venueId), CancellationToken.None);

        result.Error.Should().Be(Sporeo.Fixtures.Domain.Common.Errors.Venue.NotFound(venueId));
    }

    private static Venue CreateVenueWithoutCoordinates() =>
        Venue.CreateFromProvider(
            "National Stadium",
            TestProviders.Ref("1", "thesportsdb"),
            Address.Create(null, "Warsaw", "Poland").Value).Value;

    private EnrichVenueLocationCommandHandler CreateHandler(Venue venue, Result<GeocodedLocation> geocodingResult)
    {
        _repository.GetGeocodingInputAsync(venue.Id, Arg.Any<CancellationToken>())
            .Returns(new VenueGeocodingInput(
                venue.Name,
                venue.Address?.Street,
                venue.Address?.City,
                venue.Address?.Country,
                venue.Coordinates is not null));
        _repository.GetByIdAsync(venue.Id, Arg.Any<CancellationToken>())
            .Returns(venue);

        _geocoding.GetVenueLocationAsync(
                Arg.Any<string>(),
                Arg.Any<string?>(),
                Arg.Any<string?>(),
                Arg.Any<string?>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(geocodingResult);

        return new EnrichVenueLocationCommandHandler(
            _repository,
            _geocoding,
            _scopeFactory,
            NullLogger<EnrichVenueLocationCommandHandler>.Instance);
    }
}
