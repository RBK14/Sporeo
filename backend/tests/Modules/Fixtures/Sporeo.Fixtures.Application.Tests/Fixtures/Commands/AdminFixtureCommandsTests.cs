using FluentAssertions;
using NSubstitute;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Fixtures.Commands.ChangeFixtureStatus;
using Sporeo.Fixtures.Application.Fixtures.Commands.UnlockFixtureForSync;
using Sporeo.Fixtures.Application.Fixtures.Commands.UpdateFixtureMetadata;
using Sporeo.Fixtures.Application.Fixtures.Common;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using AppErrors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Application.Tests.Fixtures.Commands;

public sealed class AdminFixtureCommandsTests
{
    private static readonly DateTimeOffset StartDate = new(2026, 11, 1, 18, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset NewStartDate = new(2026, 11, 2, 20, 0, 0, TimeSpan.Zero);

    private readonly IFixtureRepository _fixtureRepository = Substitute.For<IFixtureRepository>();
    private readonly IVenueRepository _venueRepository = Substitute.For<IVenueRepository>();
    private readonly IAggregateLock _aggregateLock = Substitute.For<IAggregateLock>();
    private readonly FixtureLock _fixtureLock;
    private readonly LeagueId _leagueId = LeagueId.New();

    public AdminFixtureCommandsTests()
    {
        _aggregateLock.AcquireLeaguesAsync(Arg.Any<IEnumerable<LeagueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());
        _aggregateLock.AcquireVenuesAsync(Arg.Any<IEnumerable<VenueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        _fixtureLock = new FixtureLock(_fixtureRepository, _aggregateLock);
    }

    [Fact]
    public async Task UpdateMetadata_ShouldUpdateFixtureAndLockItFromSync()
    {
        var fixture = ArrangeProviderFixture();

        var result = await UpdateMetadataHandler().Handle(
            UpdateCommand(fixture.Id, "Renamed", venueId: null),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        fixture.Name.Should().Be("Renamed");
        fixture.StartDate.Should().Be(NewStartDate);
        fixture.LeagueId.Should().Be(_leagueId);
        fixture.IsManuallyEdited.Should().BeTrue();
    }

    [Fact]
    public async Task UpdateMetadata_ShouldLockLeagueThenVenuesBeforeLoadingFixture()
    {
        var oldVenue = Venue.CreateManually("Old Stadium").Value;
        var newVenue = Venue.CreateManually("New Stadium").Value;
        var fixture = ArrangeProviderFixture(oldVenue.Id);
        _venueRepository.GetByIdIncludingDeletedAsync(newVenue.Id, Arg.Any<CancellationToken>()).Returns(newVenue);

        await UpdateMetadataHandler().Handle(UpdateCommand(fixture.Id, "Renamed", newVenue.Id), CancellationToken.None);

        Received.InOrder(() =>
        {
            _aggregateLock.AcquireLeaguesAsync(
                Arg.Is<IEnumerable<LeagueId>>(ids => ids.Single() == _leagueId),
                LockPurpose.AdminCommand,
                Arg.Any<CancellationToken>());
            _aggregateLock.AcquireVenuesAsync(
                Arg.Is<IEnumerable<VenueId>>(ids => ids.Count() == 2 && ids.Contains(oldVenue.Id) && ids.Contains(newVenue.Id)),
                LockPurpose.AdminCommand,
                Arg.Any<CancellationToken>());
            _fixtureRepository.GetByIdIncludingDeletedAsync(fixture.Id, Arg.Any<CancellationToken>());
        });
        fixture.VenueId.Should().Be(newVenue.Id);
    }

    [Fact]
    public async Task UpdateMetadata_WithNullVenue_ShouldUnassignVenue()
    {
        var fixture = ArrangeProviderFixture(VenueId.New());

        var result = await UpdateMetadataHandler().Handle(UpdateCommand(fixture.Id, "Renamed", venueId: null), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        fixture.VenueId.Should().BeNull();
    }

    [Fact]
    public async Task UpdateMetadata_WithDeletedVenue_ShouldFailWithoutAssigning()
    {
        var deletedVenue = Venue.CreateManually("Closed Stadium").Value;
        deletedVenue.Delete();
        var fixture = ArrangeProviderFixture();
        _venueRepository.GetByIdIncludingDeletedAsync(deletedVenue.Id, Arg.Any<CancellationToken>()).Returns(deletedVenue);

        var result = await UpdateMetadataHandler().Handle(UpdateCommand(fixture.Id, "Renamed", deletedVenue.Id), CancellationToken.None);

        result.Error.Should().Be(Errors.Venue.Deleted);
        fixture.VenueId.Should().BeNull();
    }

    [Fact]
    public async Task UpdateMetadata_WithUnknownVenue_ShouldReturnVenueNotFound()
    {
        var venueId = VenueId.New();
        var fixture = ArrangeProviderFixture();

        var result = await UpdateMetadataHandler().Handle(UpdateCommand(fixture.Id, "Renamed", venueId), CancellationToken.None);

        result.Error.Should().Be(Errors.Venue.NotFound(venueId));
    }

    [Fact]
    public async Task UpdateMetadata_ShouldBeIdempotent()
    {
        var venue = Venue.CreateManually("Stadium").Value;
        var fixture = ArrangeProviderFixture();
        _venueRepository.GetByIdIncludingDeletedAsync(venue.Id, Arg.Any<CancellationToken>()).Returns(venue);
        var handler = UpdateMetadataHandler();

        var first = await handler.Handle(UpdateCommand(fixture.Id, "Renamed", venue.Id), CancellationToken.None);

        // The second call sees the fixture as committed by the first one.
        _fixtureRepository.GetLockTargetsAsync(fixture.Id, Arg.Any<CancellationToken>())
            .Returns(new FixtureLockTargets(fixture.LeagueId, fixture.VenueId));
        var second = await handler.Handle(UpdateCommand(fixture.Id, "Renamed", venue.Id), CancellationToken.None);

        first.IsSuccess.Should().BeTrue();
        second.IsSuccess.Should().BeTrue();
        fixture.Name.Should().Be("Renamed");
        fixture.VenueId.Should().Be(venue.Id);
    }

    [Fact]
    public async Task UpdateMetadata_WhenFixtureDoesNotExist_ShouldReturnNotFound()
    {
        var fixtureId = FixtureId.New();

        var result = await UpdateMetadataHandler().Handle(UpdateCommand(fixtureId, "Renamed", null), CancellationToken.None);

        result.Error.Should().Be(Errors.Fixture.NotFound(fixtureId));
        await _aggregateLock.DidNotReceiveWithAnyArgs().AcquireLeaguesAsync(default!, default, default);
    }

    [Fact]
    public async Task UpdateMetadata_WhenLeagueIsBusy_ShouldFailWithoutLoadingFixture()
    {
        var fixture = ArrangeProviderFixture();
        _aggregateLock.AcquireLeaguesAsync(Arg.Any<IEnumerable<LeagueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(AppErrors.Locking.ResourceBusy));

        var result = await UpdateMetadataHandler().Handle(UpdateCommand(fixture.Id, "Renamed", null), CancellationToken.None);

        result.Error.Should().Be(AppErrors.Locking.ResourceBusy);
        fixture.Name.Should().Be("Home vs Away");
        await _fixtureRepository.DidNotReceiveWithAnyArgs().GetByIdIncludingDeletedAsync(default!, default);
    }

    [Fact]
    public async Task UpdateMetadata_WhenVenueChangedBeforeLock_ShouldReturnResourceBusy()
    {
        // Committed meanwhile by a synchronization: a venue the locks do not cover.
        var fixture = ArrangeProviderFixture(VenueId.New());
        // Read before locking: no venue.
        _fixtureRepository.GetLockTargetsAsync(fixture.Id, Arg.Any<CancellationToken>())
            .Returns(new FixtureLockTargets(fixture.LeagueId, null));

        var result = await UpdateMetadataHandler().Handle(UpdateCommand(fixture.Id, "Renamed", null), CancellationToken.None);

        result.Error.Should().Be(AppErrors.Locking.ResourceBusy);
        fixture.Name.Should().Be("Home vs Away");
    }

    [Fact]
    public async Task UpdateMetadata_ForFixtureWithoutLeague_ShouldNotLockAnyLeague()
    {
        var fixture = Fixture.CreateManually(SportId.New(), null, null, "Home vs Away", StartDate).Value;
        ArrangeFixture(fixture);

        var result = await UpdateMetadataHandler().Handle(UpdateCommand(fixture.Id, "Renamed", null), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _aggregateLock.DidNotReceiveWithAnyArgs().AcquireLeaguesAsync(default!, default, default);
    }

    [Fact]
    public async Task ChangeStatus_ShouldChangeStatusUnderLeagueLock()
    {
        var fixture = ArrangeProviderFixture();

        var result = await new ChangeFixtureStatusCommandHandler(_fixtureLock)
            .Handle(new ChangeFixtureStatusCommand(fixture.Id, FixtureStatus.Postponed), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        fixture.Status.Should().Be(FixtureStatus.Postponed);
        fixture.IsManuallyEdited.Should().BeTrue();
        Received.InOrder(() =>
        {
            _aggregateLock.AcquireLeaguesAsync(
                Arg.Is<IEnumerable<LeagueId>>(ids => ids.Single() == _leagueId),
                LockPurpose.AdminCommand,
                Arg.Any<CancellationToken>());
            _fixtureRepository.GetByIdIncludingDeletedAsync(fixture.Id, Arg.Any<CancellationToken>());
        });
        await _aggregateLock.DidNotReceiveWithAnyArgs().AcquireVenuesAsync(default!, default, default);
    }

    [Fact]
    public async Task ChangeStatus_ShouldBeIdempotent()
    {
        var fixture = ArrangeProviderFixture();
        var handler = new ChangeFixtureStatusCommandHandler(_fixtureLock);

        var first = await handler.Handle(new ChangeFixtureStatusCommand(fixture.Id, FixtureStatus.Cancelled), CancellationToken.None);
        var second = await handler.Handle(new ChangeFixtureStatusCommand(fixture.Id, FixtureStatus.Cancelled), CancellationToken.None);

        first.IsSuccess.Should().BeTrue();
        second.IsSuccess.Should().BeTrue();
        fixture.Status.Should().Be(FixtureStatus.Cancelled);
    }

    [Fact]
    public async Task ChangeStatus_ShouldRestoreCancelledFixture()
    {
        var fixture = ArrangeProviderFixture();
        var handler = new ChangeFixtureStatusCommandHandler(_fixtureLock);
        await handler.Handle(new ChangeFixtureStatusCommand(fixture.Id, FixtureStatus.Cancelled), CancellationToken.None);

        var result = await handler.Handle(new ChangeFixtureStatusCommand(fixture.Id, FixtureStatus.Scheduled), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        fixture.Status.Should().Be(FixtureStatus.Scheduled);
        fixture.IsManuallyEdited.Should().BeTrue();
    }

    [Fact]
    public async Task ChangeStatus_WithDisallowedTransition_ShouldReturnInvalidStatusTransition()
    {
        var fixture = ArrangeProviderFixture();
        var handler = new ChangeFixtureStatusCommandHandler(_fixtureLock);
        await handler.Handle(new ChangeFixtureStatusCommand(fixture.Id, FixtureStatus.Cancelled), CancellationToken.None);

        var result = await handler.Handle(new ChangeFixtureStatusCommand(fixture.Id, FixtureStatus.Finished), CancellationToken.None);

        result.Error.Should().Be(Errors.Fixture.InvalidStatusTransition);
        fixture.Status.Should().Be(FixtureStatus.Cancelled);
    }

    [Fact]
    public async Task ChangeStatus_WhenFixtureDoesNotExist_ShouldReturnNotFound()
    {
        var fixtureId = FixtureId.New();

        var result = await new ChangeFixtureStatusCommandHandler(_fixtureLock)
            .Handle(new ChangeFixtureStatusCommand(fixtureId, FixtureStatus.Cancelled), CancellationToken.None);

        result.Error.Code.Should().Be(Errors.Fixture.NotFoundCode);
    }

    [Fact]
    public async Task Unlock_ShouldClearManualEditFlag()
    {
        var fixture = ArrangeProviderFixture();
        fixture.CorrectManually("Renamed", StartDate, venueId: null);

        var result = await new UnlockFixtureForSyncCommandHandler(_fixtureLock)
            .Handle(new UnlockFixtureForSyncCommand(fixture.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        fixture.IsManuallyEdited.Should().BeFalse();
    }

    [Fact]
    public async Task Unlock_ForManuallyCreatedFixture_ShouldReturnNotLinkedToProvider()
    {
        var fixture = Fixture.CreateManually(SportId.New(), _leagueId, null, "Home vs Away", StartDate).Value;
        ArrangeFixture(fixture);

        var result = await new UnlockFixtureForSyncCommandHandler(_fixtureLock)
            .Handle(new UnlockFixtureForSyncCommand(fixture.Id), CancellationToken.None);

        result.Error.Should().Be(Errors.Fixture.NotLinkedToProvider);
        fixture.IsManuallyEdited.Should().BeTrue();
    }

    private UpdateFixtureMetadataCommandHandler UpdateMetadataHandler() =>
        new(_fixtureLock, _venueRepository);

    private static UpdateFixtureMetadataCommand UpdateCommand(FixtureId fixtureId, string name, VenueId? venueId) =>
        new(fixtureId, new UpdateFixtureMetadataDto(name, NewStartDate, venueId));

    private Fixture ArrangeProviderFixture(VenueId? venueId = null)
    {
        var fixture = Fixture.CreateFromProvider(
            SportId.New(),
            _leagueId,
            null,
            "Home vs Away",
            StartDate,
            TestProviders.Ref("event-1", "thesportsdb"),
            venueId: venueId).Value;

        ArrangeFixture(fixture);
        return fixture;
    }

    private void ArrangeFixture(Fixture fixture)
    {
        _fixtureRepository.GetLockTargetsAsync(fixture.Id, Arg.Any<CancellationToken>())
            .Returns(new FixtureLockTargets(fixture.LeagueId, fixture.VenueId));
        _fixtureRepository.GetByIdIncludingDeletedAsync(fixture.Id, Arg.Any<CancellationToken>())
            .Returns(fixture);
    }
}
