// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using NSubstitute;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common;
using Sporeo.Fixtures.Application.Common.Deletion;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Seasons.Data;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Tests.Common.Deletion;

public sealed class AggregateDeletionCascadeTests
{
    private static readonly DateTimeOffset StartDate = new(2026, 3, 1, 18, 0, 0, TimeSpan.Zero);

    private readonly ILeagueRepository _leagueRepository = Substitute.For<ILeagueRepository>();
    private readonly ISeasonRepository _seasonRepository = Substitute.For<ISeasonRepository>();
    private readonly IFixtureRepository _fixtureRepository = Substitute.For<IFixtureRepository>();
    private readonly IAggregateLock _aggregateLock = Substitute.For<IAggregateLock>();
    private readonly AggregateDeletionCascade _cascade;

    public AggregateDeletionCascadeTests()
    {
        _leagueRepository.GetBySportIdAsync(Arg.Any<SportId>(), Arg.Any<CancellationToken>()).Returns([]);
        _seasonRepository.GetByLeagueIdsAsync(Arg.Any<IReadOnlyCollection<LeagueId>>(), Arg.Any<CancellationToken>()).Returns([]);
        _fixtureRepository.GetBySportIdAsync(Arg.Any<SportId>(), Arg.Any<CancellationToken>()).Returns([]);
        _fixtureRepository.GetByLeagueIdsAsync(Arg.Any<IReadOnlyCollection<LeagueId>>(), Arg.Any<SportId?>(), Arg.Any<CancellationToken>()).Returns([]);
        _fixtureRepository.GetBySeasonIdsAsync(Arg.Any<IReadOnlyCollection<SeasonId>>(), Arg.Any<SportId?>(), Arg.Any<CancellationToken>()).Returns([]);

        _aggregateLock.AcquireSportsAsync(Arg.Any<IEnumerable<SportId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());
        _aggregateLock.AcquireLeaguesAsync(Arg.Any<IEnumerable<LeagueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());
        _aggregateLock.AcquireVenuesAsync(Arg.Any<IEnumerable<VenueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        _cascade = new AggregateDeletionCascade(_leagueRepository, _seasonRepository, _fixtureRepository, _aggregateLock);
    }

    [Fact]
    public async Task DeleteSportAsync_ShouldDeleteLeaguesSeasonsAndAllFixturesOfSport()
    {
        var sport = Sport.Create("Football").Value;
        var league = League.CreateFromProvider(sport.Id, "Premier League", "England", TestProviders.Ref("4328", "provider-a")).Value;
        var season = Season.Create(league.Id, "2025/2026").Value;
        var leagueFixture = CreateFixture(sport.Id, league.Id, null);
        var seasonOnlyFixture = CreateFixture(sport.Id, null, season.Id);
        var sportOnlyFixture = CreateFixture(sport.Id, null, null);

        _leagueRepository.GetBySportIdAsync(sport.Id, Arg.Any<CancellationToken>()).Returns([league]);
        _seasonRepository.GetByLeagueIdsAsync(
                Arg.Is<IReadOnlyCollection<LeagueId>>(ids => ids.Single() == league.Id),
                Arg.Any<CancellationToken>())
            .Returns([season]);
        _fixtureRepository.GetByLeagueIdsAsync(Arg.Any<IReadOnlyCollection<LeagueId>>(), Arg.Any<SportId?>(), Arg.Any<CancellationToken>())
            .Returns([leagueFixture]);
        _fixtureRepository.GetBySeasonIdsAsync(
                Arg.Is<IReadOnlyCollection<SeasonId>>(ids => ids.Single() == season.Id),
                Arg.Any<SportId?>(),
                Arg.Any<CancellationToken>())
            .Returns([seasonOnlyFixture]);
        // The same tracked instance can be returned by more than one lookup.
        _fixtureRepository.GetBySportIdAsync(sport.Id, Arg.Any<CancellationToken>())
            .Returns([leagueFixture, sportOnlyFixture]);

        var result = await _cascade.DeleteSportAsync(sport, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        sport.IsDeleted.Should().BeTrue();
        league.IsDeleted.Should().BeTrue();
        league.IsMonitored.Should().BeFalse();
        season.IsDeleted.Should().BeTrue();
        leagueFixture.IsDeleted.Should().BeTrue();
        seasonOnlyFixture.IsDeleted.Should().BeTrue();
        sportOnlyFixture.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteLeagueAsync_ShouldDeleteSeasonsAndFixturesIncludingFinishedOnes()
    {
        var sportId = SportId.New();
        var league = League.CreateManually(sportId, "Premier League", "England").Value;
        var season = Season.Create(league.Id, "2025/2026").Value;
        season.MarkAsCurrent();
        var finishedFixture = CreateFixture(sportId, league.Id, season.Id);
        finishedFixture.ChangeStatusManually(FixtureStatus.Finished).IsSuccess.Should().BeTrue();

        _seasonRepository.GetByLeagueIdsAsync(Arg.Any<IReadOnlyCollection<LeagueId>>(), Arg.Any<CancellationToken>())
            .Returns([season]);
        _fixtureRepository.GetByLeagueIdsAsync(Arg.Any<IReadOnlyCollection<LeagueId>>(), Arg.Any<SportId?>(), Arg.Any<CancellationToken>())
            .Returns([finishedFixture]);

        var result = await _cascade.DeleteLeagueAsync(league, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        league.IsDeleted.Should().BeTrue();
        season.IsDeleted.Should().BeTrue();
        season.IsCurrent.Should().BeFalse();
        finishedFixture.IsDeleted.Should().BeTrue();
        await _leagueRepository.DidNotReceiveWithAnyArgs().GetBySportIdAsync(default!, default);
    }

    [Fact]
    public async Task DeleteSeasonAsync_ShouldDeleteOnlyFixturesOfSeason()
    {
        var sportId = SportId.New();
        var leagueId = LeagueId.New();
        var season = Season.Create(leagueId, "2025/2026").Value;
        var seasonFixture = CreateFixture(sportId, leagueId, season.Id);

        _fixtureRepository.GetBySeasonIdsAsync(
                Arg.Is<IReadOnlyCollection<SeasonId>>(ids => ids.Single() == season.Id),
                Arg.Any<SportId?>(),
                Arg.Any<CancellationToken>())
            .Returns([seasonFixture]);

        var result = await _cascade.DeleteSeasonAsync(season, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        season.IsDeleted.Should().BeTrue();
        seasonFixture.IsDeleted.Should().BeTrue();
        await _fixtureRepository.DidNotReceiveWithAnyArgs().GetByLeagueIdsAsync(default!, default, default);
        await _seasonRepository.DidNotReceiveWithAnyArgs().GetByLeagueIdsAsync(default!, default);
    }

    [Fact]
    public async Task DeleteLeagueAsync_WhenAlreadyDeleted_ShouldSucceedAndRemainDeleted()
    {
        var league = League.CreateManually(SportId.New(), "Premier League", "England").Value;
        league.Delete();

        var result = await _cascade.DeleteLeagueAsync(league, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        league.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteSportAsync_ShouldLockSportThenAllItsLeagues()
    {
        var sport = Sport.Create("Football").Value;
        var first = League.CreateManually(sport.Id, "Premier League", "England").Value;
        var second = League.CreateManually(sport.Id, "Championship", "England").Value;
        _leagueRepository.GetBySportIdAsync(sport.Id, Arg.Any<CancellationToken>()).Returns([first, second]);

        var result = await _cascade.DeleteSportAsync(sport, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        Received.InOrder(() =>
        {
            _aggregateLock.AcquireSportsAsync(
                Arg.Is<IEnumerable<SportId>>(ids => ids.Single() == sport.Id),
                LockPurpose.AdminCommand,
                Arg.Any<CancellationToken>());
            _aggregateLock.AcquireLeaguesAsync(
                Arg.Is<IEnumerable<LeagueId>>(ids => ids.ToHashSet().SetEquals(new[] { first.Id, second.Id })),
                LockPurpose.AdminCommand,
                Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task DeleteLeagueAsync_WhenLeagueIsBusy_ShouldFailWithoutDeletingAnything()
    {
        var league = League.CreateManually(SportId.New(), "Premier League", "England").Value;
        var season = Season.Create(league.Id, "2025/2026").Value;
        _seasonRepository.GetByLeagueIdsAsync(Arg.Any<IReadOnlyCollection<LeagueId>>(), Arg.Any<CancellationToken>())
            .Returns([season]);
        _aggregateLock.AcquireLeaguesAsync(Arg.Any<IEnumerable<LeagueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(Errors.Locking.ResourceBusy));

        var result = await _cascade.DeleteLeagueAsync(league, CancellationToken.None);

        result.Error.Should().Be(Errors.Locking.ResourceBusy);
        league.IsDeleted.Should().BeFalse();
        season.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteSeasonAsync_ShouldLockParentLeague()
    {
        var season = Season.Create(LeagueId.New(), "2025/2026").Value;

        await _cascade.DeleteSeasonAsync(season, CancellationToken.None);

        await _aggregateLock.Received(1).AcquireLeaguesAsync(
            Arg.Is<IEnumerable<LeagueId>>(ids => ids.Single() == season.LeagueId),
            LockPurpose.AdminCommand,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteSportAsync_WhenSportIsBusy_ShouldFailWithoutDeletingAnything()
    {
        var sport = Sport.Create("Football").Value;
        _aggregateLock.AcquireSportsAsync(Arg.Any<IEnumerable<SportId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(Errors.Locking.ResourceBusy));

        var result = await _cascade.DeleteSportAsync(sport, CancellationToken.None);

        result.Error.Should().Be(Errors.Locking.ResourceBusy);
        sport.IsDeleted.Should().BeFalse();
        await _leagueRepository.DidNotReceiveWithAnyArgs().GetBySportIdAsync(default!, default);
    }

    private static Fixture CreateFixture(SportId sportId, LeagueId? leagueId, SeasonId? seasonId) =>
        Fixture.CreateManually(sportId, leagueId, seasonId, "Home vs Away", StartDate).Value;
}
