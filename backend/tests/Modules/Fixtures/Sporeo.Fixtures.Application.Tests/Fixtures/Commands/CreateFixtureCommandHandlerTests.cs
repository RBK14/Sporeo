// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using NSubstitute;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Fixtures.Commands.CreateFixture;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Seasons.Data;
using Sporeo.Fixtures.Application.Sports.Data;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using AppErrors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Application.Tests.Fixtures.Commands;

public sealed class CreateFixtureCommandHandlerTests
{
    private static readonly DateTimeOffset StartDate = new(2026, 11, 1, 18, 0, 0, TimeSpan.Zero);

    private readonly IAggregateLock _aggregateLock = Substitute.For<IAggregateLock>();
    private readonly ISportRepository _sportRepository = Substitute.For<ISportRepository>();
    private readonly ILeagueRepository _leagueRepository = Substitute.For<ILeagueRepository>();
    private readonly ISeasonRepository _seasonRepository = Substitute.For<ISeasonRepository>();
    private readonly IVenueRepository _venueRepository = Substitute.For<IVenueRepository>();
    private readonly IFixtureRepository _fixtureRepository = Substitute.For<IFixtureRepository>();

    private readonly Sport _sport = Sport.Create("Football").Value;
    private readonly League _league;
    private readonly Season _season;
    private readonly Venue _venue = Venue.CreateManually("National Stadium").Value;

    public CreateFixtureCommandHandlerTests()
    {
        _league = League.CreateManually(_sport.Id, "Local League", "Poland").Value;
        _season = Season.Create(_league.Id, "2026/27").Value;

        _aggregateLock.AcquireSportsAsync(Arg.Any<IEnumerable<SportId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());
        _aggregateLock.AcquireLeaguesAsync(Arg.Any<IEnumerable<LeagueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());
        _aggregateLock.AcquireVenuesAsync(Arg.Any<IEnumerable<VenueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        _sportRepository.GetByIdIncludingDeletedAsync(_sport.Id, Arg.Any<CancellationToken>()).Returns(_sport);
        _leagueRepository.GetByIdIncludingDeletedAsync(_league.Id, Arg.Any<CancellationToken>()).Returns(_league);
        _seasonRepository.GetByIdIncludingDeletedAsync(_season.Id, Arg.Any<CancellationToken>()).Returns(_season);
        _venueRepository.GetByIdIncludingDeletedAsync(_venue.Id, Arg.Any<CancellationToken>()).Returns(_venue);
    }

    [Fact]
    public async Task Handle_ShouldAddLocalFixtureWithFullHierarchyAndVenue()
    {
        var result = await Handler().Handle(Command(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _fixtureRepository.Received(1).Add(Arg.Is<Fixture>(fixture =>
            fixture.Id == result.Value &&
            fixture.SportId == _sport.Id &&
            fixture.LeagueId == _league.Id &&
            fixture.SeasonId == _season.Id &&
            fixture.VenueId == _venue.Id &&
            fixture.Name == "Local Derby" &&
            fixture.StartDate == StartDate &&
            fixture.Status == FixtureStatus.Scheduled &&
            fixture.ExternalProviderKey == null &&
            fixture.IsManuallyEdited));
    }

    [Fact]
    public async Task Handle_WithSportOnly_ShouldAddFixtureWithoutLockingLeaguesOrVenues()
    {
        var result = await Handler().Handle(
            Command(leagueId: null, seasonId: null, venueId: null),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _fixtureRepository.Received(1).Add(Arg.Is<Fixture>(fixture =>
            fixture.LeagueId == null && fixture.SeasonId == null && fixture.VenueId == null));
        await _aggregateLock.DidNotReceiveWithAnyArgs().AcquireLeaguesAsync(default!, default, default);
        await _aggregateLock.DidNotReceiveWithAnyArgs().AcquireVenuesAsync(default!, default, default);
    }

    [Fact]
    public async Task Handle_ShouldLockSportThenLeagueThenVenueBeforeLoadingParents()
    {
        await Handler().Handle(Command(), CancellationToken.None);

        Received.InOrder(() =>
        {
            _aggregateLock.AcquireSportsAsync(
                Arg.Is<IEnumerable<SportId>>(ids => ids.Single() == _sport.Id),
                LockPurpose.AdminCommand,
                Arg.Any<CancellationToken>());
            _aggregateLock.AcquireLeaguesAsync(
                Arg.Is<IEnumerable<LeagueId>>(ids => ids.Single() == _league.Id),
                LockPurpose.AdminCommand,
                Arg.Any<CancellationToken>());
            _aggregateLock.AcquireVenuesAsync(
                Arg.Is<IEnumerable<VenueId>>(ids => ids.Single() == _venue.Id),
                LockPurpose.AdminCommand,
                Arg.Any<CancellationToken>());
            _sportRepository.GetByIdIncludingDeletedAsync(_sport.Id, Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task Handle_WhenLockIsBusy_ShouldFailWithoutLoadingParentsOrAdding()
    {
        _aggregateLock.AcquireLeaguesAsync(Arg.Any<IEnumerable<LeagueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(AppErrors.Locking.ResourceBusy));

        var result = await Handler().Handle(Command(), CancellationToken.None);

        result.Error.Should().Be(AppErrors.Locking.ResourceBusy);
        await _sportRepository.DidNotReceiveWithAnyArgs().GetByIdIncludingDeletedAsync(default!, default);
        _fixtureRepository.DidNotReceiveWithAnyArgs().Add(default!);
    }

    [Fact]
    public async Task Handle_WithUnknownSport_ShouldReturnSportNotFound()
    {
        var sportId = SportId.New();

        var result = await Handler().Handle(
            Command(sportId: sportId, leagueId: null, seasonId: null, venueId: null),
            CancellationToken.None);

        result.Error.Code.Should().Be(Errors.Sport.NotFoundCode);
        _fixtureRepository.DidNotReceiveWithAnyArgs().Add(default!);
    }

    [Fact]
    public async Task Handle_WithDeletedSport_ShouldReturnSportDeleted()
    {
        _sport.Delete();

        var result = await Handler().Handle(Command(), CancellationToken.None);

        result.Error.Should().Be(Errors.Sport.Deleted);
        _fixtureRepository.DidNotReceiveWithAnyArgs().Add(default!);
    }

    [Fact]
    public async Task Handle_WithUnknownLeague_ShouldReturnLeagueNotFound()
    {
        var result = await Handler().Handle(
            Command(leagueId: LeagueId.New(), seasonId: null),
            CancellationToken.None);

        result.Error.Code.Should().Be(Errors.League.NotFoundCode);
    }

    [Fact]
    public async Task Handle_WithDeletedLeague_ShouldReturnLeagueDeleted()
    {
        _league.Delete();

        var result = await Handler().Handle(Command(), CancellationToken.None);

        result.Error.Should().Be(Errors.League.Deleted);
    }

    [Fact]
    public async Task Handle_WithLeagueOfAnotherSport_ShouldReturnInconsistentHierarchy()
    {
        var otherSport = Sport.Create("Basketball").Value;
        _sportRepository.GetByIdIncludingDeletedAsync(otherSport.Id, Arg.Any<CancellationToken>()).Returns(otherSport);

        var result = await Handler().Handle(Command(sportId: otherSport.Id), CancellationToken.None);

        result.Error.Should().Be(Errors.League.InconsistentHierarchy);
        _fixtureRepository.DidNotReceiveWithAnyArgs().Add(default!);
    }

    [Fact]
    public async Task Handle_WithUnknownSeason_ShouldReturnSeasonNotFound()
    {
        var result = await Handler().Handle(Command(seasonId: SeasonId.New()), CancellationToken.None);

        result.Error.Code.Should().Be(Errors.Season.NotFoundCode);
    }

    [Fact]
    public async Task Handle_WithDeletedSeason_ShouldReturnSeasonDeleted()
    {
        _season.Delete();

        var result = await Handler().Handle(Command(), CancellationToken.None);

        result.Error.Should().Be(Errors.Season.Deleted);
    }

    [Fact]
    public async Task Handle_WithSeasonOfAnotherLeague_ShouldReturnInconsistentHierarchy()
    {
        var otherLeague = League.CreateManually(_sport.Id, "Other League", null).Value;
        _leagueRepository.GetByIdIncludingDeletedAsync(otherLeague.Id, Arg.Any<CancellationToken>()).Returns(otherLeague);

        var result = await Handler().Handle(Command(leagueId: otherLeague.Id), CancellationToken.None);

        result.Error.Should().Be(Errors.Season.InconsistentHierarchy);
        _fixtureRepository.DidNotReceiveWithAnyArgs().Add(default!);
    }

    [Fact]
    public async Task Handle_WithUnknownVenue_ShouldReturnVenueNotFound()
    {
        var result = await Handler().Handle(Command(venueId: VenueId.New()), CancellationToken.None);

        result.Error.Code.Should().Be(Errors.Venue.NotFoundCode);
    }

    [Fact]
    public async Task Handle_WithDeletedVenue_ShouldReturnVenueDeleted()
    {
        _venue.Delete();

        var result = await Handler().Handle(Command(), CancellationToken.None);

        result.Error.Should().Be(Errors.Venue.Deleted);
        _fixtureRepository.DidNotReceiveWithAnyArgs().Add(default!);
    }

    [Fact]
    public async Task Handle_WithBlankName_ShouldReturnDomainError()
    {
        var result = await Handler().Handle(Command(name: "   "), CancellationToken.None);

        result.Error.Should().Be(Errors.Fixture.EmptyName);
        _fixtureRepository.DidNotReceiveWithAnyArgs().Add(default!);
    }

    private CreateFixtureCommandHandler Handler() => new(
        _aggregateLock,
        _sportRepository,
        _leagueRepository,
        _seasonRepository,
        _venueRepository,
        _fixtureRepository);

    // Defaults to the full, consistent hierarchy; pass null to leave an optional parent out.
    private CreateFixtureCommand Command(
        SportId? sportId = null,
        Optional<LeagueId?> leagueId = default,
        Optional<SeasonId?> seasonId = default,
        Optional<VenueId?> venueId = default,
        string name = "Local Derby") => new(
        sportId ?? _sport.Id,
        leagueId.HasValue ? leagueId.Value : _league.Id,
        seasonId.HasValue ? seasonId.Value : _season.Id,
        name,
        StartDate,
        venueId.HasValue ? venueId.Value : _venue.Id);

    // Tells an explicit null apart from an omitted argument.
    private readonly record struct Optional<T>(T Value)
    {
        public bool HasValue { get; } = true;

        public static implicit operator Optional<T>(T value) => new(value);
    }
}
