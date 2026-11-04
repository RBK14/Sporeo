using FluentAssertions;
using NSubstitute;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Venues.Commands.RetryVenueGeocoding;
using Sporeo.Fixtures.Application.Venues.Commands.UnlockVenueForSync;
using Sporeo.Fixtures.Application.Venues.Commands.UpdateVenueCoordinates;
using Sporeo.Fixtures.Application.Venues.Commands.UpdateVenueMetadata;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.Enums;
using Sporeo.Fixtures.Domain.Venues.Events;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using AppErrors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Application.Tests.Venues.Commands;

public sealed class AdminVenueCommandsTests
{
    private readonly IVenueRepository _venueRepository = Substitute.For<IVenueRepository>();
    private readonly IAggregateLock _aggregateLock = Substitute.For<IAggregateLock>();

    public AdminVenueCommandsTests()
    {
        _aggregateLock.AcquireVenuesAsync(Arg.Any<IEnumerable<VenueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());
        _venueRepository.GetByIdsAsync(Arg.Any<IEnumerable<VenueId>>(), Arg.Any<CancellationToken>())
            .Returns([]);
    }

    [Fact]
    public async Task UpdateCoordinates_ShouldSetLocationAndLockVenueFromSync()
    {
        var venue = ArrangeVenue(CreateProviderVenue());

        var result = await UpdateCoordinatesHandler().Handle(
            new UpdateVenueCoordinatesCommand(venue.Id, new UpdateVenueCoordinatesDto(52.2, 21.0, "Main St 1", "Warsaw", "Poland")),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        venue.Coordinates.Should().Be(Coordinates.Create(52.2, 21.0).Value);
        venue.Address.Should().Be(Address.Create("Main St 1", "Warsaw", "Poland").Value);
        venue.GeocodingStatus.Should().Be(GeocodingStatus.Resolved);
        venue.IsManuallyEdited.Should().BeTrue();
        venue.Name.Should().Be("National Stadium");
    }

    [Fact]
    public async Task UpdateCoordinates_ShouldLockVenueBeforeLoadingIt()
    {
        var venue = ArrangeVenue(CreateProviderVenue());

        await UpdateCoordinatesHandler().Handle(
            new UpdateVenueCoordinatesCommand(venue.Id, new UpdateVenueCoordinatesDto(52.2, 21.0, null, null, null)),
            CancellationToken.None);

        Received.InOrder(() =>
        {
            _aggregateLock.AcquireVenuesAsync(
                Arg.Is<IEnumerable<VenueId>>(ids => ids.Single() == venue.Id),
                LockPurpose.AdminCommand,
                Arg.Any<CancellationToken>());
            _venueRepository.GetByIdIncludingDeletedAsync(venue.Id, Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task UpdateCoordinates_WithInvalidLatitude_ShouldFailWithoutLocking()
    {
        var venue = ArrangeVenue(CreateProviderVenue());

        var result = await UpdateCoordinatesHandler().Handle(
            new UpdateVenueCoordinatesCommand(venue.Id, new UpdateVenueCoordinatesDto(91, 21.0, null, null, null)),
            CancellationToken.None);

        result.Error.Should().Be(Errors.Venue.Coordinates.InvalidLatitude);
        await _aggregateLock.DidNotReceiveWithAnyArgs().AcquireVenuesAsync(default!, default, default);
    }

    [Fact]
    public async Task UpdateCoordinates_OnDeletedVenue_ShouldReturnDeleted()
    {
        var venue = CreateProviderVenue();
        venue.Delete();
        ArrangeVenue(venue);

        var result = await UpdateCoordinatesHandler().Handle(
            new UpdateVenueCoordinatesCommand(venue.Id, new UpdateVenueCoordinatesDto(52.2, 21.0, null, null, null)),
            CancellationToken.None);

        result.Error.Should().Be(Errors.Venue.Deleted);
        venue.Coordinates.Should().BeNull();
    }

    [Fact]
    public async Task UpdateCoordinates_WhenVenueDoesNotExist_ShouldReturnNotFound()
    {
        var venueId = VenueId.New();

        var result = await UpdateCoordinatesHandler().Handle(
            new UpdateVenueCoordinatesCommand(venueId, new UpdateVenueCoordinatesDto(52.2, 21.0, null, null, null)),
            CancellationToken.None);

        result.Error.Should().Be(Errors.Venue.NotFound(venueId));
    }

    [Fact]
    public async Task RetryGeocoding_ShouldQueueOnlyVenuesWithoutCoordinates()
    {
        var withoutCoordinates = CreateProviderVenue();
        withoutCoordinates.MarkGeocodingFailed(GeocodingStatus.NotFound, "Geocoding.NotFound");
        var withCoordinates = Venue.CreateFromProvider(
            "Geocoded",
            TestProviders.Ref("venue-2", "thesportsdb"),
            coordinates: Coordinates.Create(52.2, 21.0).Value).Value;
        var unknownId = VenueId.New();
        withoutCoordinates.ClearDomainEvents();
        withCoordinates.ClearDomainEvents();
        _venueRepository.GetByIdsAsync(Arg.Any<IEnumerable<VenueId>>(), Arg.Any<CancellationToken>())
            .Returns([withoutCoordinates, withCoordinates]);

        var result = await new RetryVenueGeocodingCommandHandler(_venueRepository, _aggregateLock).Handle(
            new RetryVenueGeocodingCommand([withoutCoordinates.Id, withCoordinates.Id, unknownId, withoutCoordinates.Id]),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(new RetryVenueGeocodingResultDto(Queued: 1, Skipped: 2));
        withoutCoordinates.GeocodingStatus.Should().Be(GeocodingStatus.Pending);
        withoutCoordinates.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<VenueGeocodingRequestedDomainEvent>();
        withCoordinates.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public async Task RetryGeocoding_ShouldLockAllVenuesBeforeLoadingThem()
    {
        var first = VenueId.New();
        var second = VenueId.New();

        await new RetryVenueGeocodingCommandHandler(_venueRepository, _aggregateLock).Handle(
            new RetryVenueGeocodingCommand([first, second]),
            CancellationToken.None);

        Received.InOrder(() =>
        {
            _aggregateLock.AcquireVenuesAsync(
                Arg.Is<IEnumerable<VenueId>>(ids => ids.Count() == 2 && ids.Contains(first) && ids.Contains(second)),
                LockPurpose.AdminCommand,
                Arg.Any<CancellationToken>());
            _venueRepository.GetByIdsAsync(Arg.Any<IEnumerable<VenueId>>(), Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task RetryGeocoding_WhenVenuesAreBusy_ShouldFailWithoutLoading()
    {
        _aggregateLock.AcquireVenuesAsync(Arg.Any<IEnumerable<VenueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(AppErrors.Locking.ResourceBusy));

        var result = await new RetryVenueGeocodingCommandHandler(_venueRepository, _aggregateLock).Handle(
            new RetryVenueGeocodingCommand([VenueId.New()]),
            CancellationToken.None);

        result.Error.Should().Be(AppErrors.Locking.ResourceBusy);
        await _venueRepository.DidNotReceiveWithAnyArgs().GetByIdsAsync(default!, default);
    }

    [Fact]
    public async Task Unlock_ShouldClearManualEditFlag()
    {
        var venue = CreateProviderVenue();
        venue.UpdateManually("Renamed");
        ArrangeVenue(venue);

        var result = await new UnlockVenueForSyncCommandHandler(_venueRepository, _aggregateLock)
            .Handle(new UnlockVenueForSyncCommand(venue.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        venue.IsManuallyEdited.Should().BeFalse();
    }

    [Fact]
    public async Task Unlock_ForManuallyCreatedVenue_ShouldReturnNotLinkedToProvider()
    {
        var venue = ArrangeVenue(Venue.CreateManually("Local Pitch").Value);

        var result = await new UnlockVenueForSyncCommandHandler(_venueRepository, _aggregateLock)
            .Handle(new UnlockVenueForSyncCommand(venue.Id), CancellationToken.None);

        result.Error.Should().Be(Errors.Venue.NotLinkedToProvider);
        venue.IsManuallyEdited.Should().BeTrue();
    }

    [Fact]
    public async Task UpdateMetadata_ShouldRenameVenueKeepLocationAndLockItFromSync()
    {
        var coordinates = Coordinates.Create(52.2, 21.0).Value;
        var venue = ArrangeVenue(Venue.CreateFromProvider("National Stadium", TestProviders.Ref("venue-1", "thesportsdb"), coordinates: coordinates).Value);

        var result = await UpdateMetadataHandler().Handle(
            new UpdateVenueMetadataCommand(venue.Id, new UpdateVenueMetadataDto("PGE Narodowy")),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        venue.Name.Should().Be("PGE Narodowy");
        venue.Coordinates.Should().Be(coordinates);
        venue.IsManuallyEdited.Should().BeTrue();
    }

    [Fact]
    public async Task UpdateMetadata_ShouldLockVenueBeforeLoadingIt()
    {
        var venue = ArrangeVenue(CreateProviderVenue());

        await UpdateMetadataHandler().Handle(
            new UpdateVenueMetadataCommand(venue.Id, new UpdateVenueMetadataDto("PGE Narodowy")),
            CancellationToken.None);

        Received.InOrder(() =>
        {
            _aggregateLock.AcquireVenuesAsync(
                Arg.Is<IEnumerable<VenueId>>(ids => ids.Single() == venue.Id),
                LockPurpose.AdminCommand,
                Arg.Any<CancellationToken>());
            _venueRepository.GetByIdIncludingDeletedAsync(venue.Id, Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task UpdateMetadata_WhenVenueIsBusy_ShouldFailWithoutLoading()
    {
        var venue = ArrangeVenue(CreateProviderVenue());
        _aggregateLock.AcquireVenuesAsync(Arg.Any<IEnumerable<VenueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(AppErrors.Locking.ResourceBusy));

        var result = await UpdateMetadataHandler().Handle(
            new UpdateVenueMetadataCommand(venue.Id, new UpdateVenueMetadataDto("PGE Narodowy")),
            CancellationToken.None);

        result.Error.Should().Be(AppErrors.Locking.ResourceBusy);
        await _venueRepository.DidNotReceiveWithAnyArgs().GetByIdIncludingDeletedAsync(default!, default);
        venue.Name.Should().Be("National Stadium");
    }

    [Fact]
    public async Task UpdateMetadata_OnDeletedVenue_ShouldReturnDeleted()
    {
        var venue = CreateProviderVenue();
        venue.Delete();
        ArrangeVenue(venue);

        var result = await UpdateMetadataHandler().Handle(
            new UpdateVenueMetadataCommand(venue.Id, new UpdateVenueMetadataDto("PGE Narodowy")),
            CancellationToken.None);

        result.Error.Should().Be(Errors.Venue.Deleted);
        venue.Name.Should().Be("National Stadium");
    }

    [Fact]
    public async Task UpdateMetadata_WhenVenueDoesNotExist_ShouldReturnNotFound()
    {
        var venueId = VenueId.New();

        var result = await UpdateMetadataHandler().Handle(
            new UpdateVenueMetadataCommand(venueId, new UpdateVenueMetadataDto("PGE Narodowy")),
            CancellationToken.None);

        result.Error.Should().Be(Errors.Venue.NotFound(venueId));
    }

    private UpdateVenueMetadataCommandHandler UpdateMetadataHandler() =>
        new(_venueRepository, _aggregateLock);

    private UpdateVenueCoordinatesCommandHandler UpdateCoordinatesHandler() =>
        new(_venueRepository, _aggregateLock);

    private static Venue CreateProviderVenue() =>
        Venue.CreateFromProvider("National Stadium", TestProviders.Ref("venue-1", "thesportsdb")).Value;

    private Venue ArrangeVenue(Venue venue)
    {
        _venueRepository.GetByIdIncludingDeletedAsync(venue.Id, Arg.Any<CancellationToken>()).Returns(venue);
        return venue;
    }
}
