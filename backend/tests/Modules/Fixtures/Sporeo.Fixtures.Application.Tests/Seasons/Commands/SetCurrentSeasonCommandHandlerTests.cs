// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using NSubstitute;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Seasons.Commands.SetCurrentSeason;
using Sporeo.Fixtures.Application.Seasons.Common;
using Sporeo.Fixtures.Application.Seasons.Data;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using AppErrors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Application.Tests.Seasons.Commands;

public sealed class SetCurrentSeasonCommandHandlerTests
{
    private readonly LeagueId _leagueId = LeagueId.New();
    private readonly ISeasonRepository _seasonRepository = Substitute.For<ISeasonRepository>();
    private readonly IAggregateLock _aggregateLock = Substitute.For<IAggregateLock>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    public SetCurrentSeasonCommandHandlerTests()
    {
        _aggregateLock.AcquireLeaguesAsync(Arg.Any<IEnumerable<LeagueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());
    }

    [Fact]
    public async Task Handle_ShouldPersistReleasedSeasonBeforeMarkingTheNewOne()
    {
        var previous = Season.Create(_leagueId, "2024-2025").Value;
        previous.MarkAsCurrent();
        var next = Season.Create(_leagueId, "2025-2026").Value;
        ArrangeSeasons(previous, next);

        // The intermediate save must see the previous season released and the new one not yet current.
        bool? previousCurrentAtSave = null;
        bool? nextCurrentAtSave = null;
        _unitOfWork.When(unitOfWork => unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()))
            .Do(_ =>
            {
                previousCurrentAtSave = previous.IsCurrent;
                nextCurrentAtSave = next.IsCurrent;
            });

        var result = await CreateHandler().Handle(new SetCurrentSeasonCommand(next.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        previousCurrentAtSave.Should().BeFalse();
        nextCurrentAtSave.Should().BeFalse();
        previous.IsCurrent.Should().BeFalse();
        next.IsCurrent.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WhenLeagueHasNoCurrentSeason_ShouldMarkSeasonWithoutSavingInBetween()
    {
        var season = Season.Create(_leagueId, "2025-2026").Value;
        ArrangeSeasons(season);

        var result = await CreateHandler().Handle(new SetCurrentSeasonCommand(season.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        season.IsCurrent.Should().BeTrue();
        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_WhenSeasonIsAlreadyCurrent_ShouldSucceedWithoutChanges()
    {
        var current = Season.Create(_leagueId, "2025-2026").Value;
        current.MarkAsCurrent();
        var other = Season.Create(_leagueId, "2024-2025").Value;
        ArrangeSeasons(current, other);

        var result = await CreateHandler().Handle(new SetCurrentSeasonCommand(current.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        current.IsCurrent.Should().BeTrue();
        other.IsCurrent.Should().BeFalse();
        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_ShouldLockLeagueBeforeLoadingItsSeasons()
    {
        var season = Season.Create(_leagueId, "2025-2026").Value;
        ArrangeSeasons(season);

        await CreateHandler().Handle(new SetCurrentSeasonCommand(season.Id), CancellationToken.None);

        Received.InOrder(() =>
        {
            _aggregateLock.AcquireLeaguesAsync(
                Arg.Is<IEnumerable<LeagueId>>(ids => ids.Single() == _leagueId),
                LockPurpose.AdminCommand,
                Arg.Any<CancellationToken>());
            _seasonRepository.GetByLeagueIdAsync(_leagueId, Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task Handle_WhenSeasonDoesNotExist_ShouldReturnNotFoundWithoutLocking()
    {
        var seasonId = SeasonId.New();
        _seasonRepository.GetLeagueIdIncludingDeletedAsync(seasonId, Arg.Any<CancellationToken>()).Returns((LeagueId?)null);

        var result = await CreateHandler().Handle(new SetCurrentSeasonCommand(seasonId), CancellationToken.None);

        result.Error.Should().Be(Errors.Season.NotFound(seasonId));
        await _aggregateLock.DidNotReceiveWithAnyArgs().AcquireLeaguesAsync(default!, default, default);
    }

    [Fact]
    public async Task Handle_WhenSeasonIsDeleted_ShouldReturnDeletedWithoutChanges()
    {
        var current = Season.Create(_leagueId, "2025-2026").Value;
        current.MarkAsCurrent();
        var deleted = Season.Create(_leagueId, "2024-2025").Value;
        deleted.Delete();
        _seasonRepository.GetLeagueIdIncludingDeletedAsync(deleted.Id, Arg.Any<CancellationToken>()).Returns(_leagueId);
        // Deleted seasons are not loaded with the seasons of the league.
        _seasonRepository.GetByLeagueIdAsync(_leagueId, Arg.Any<CancellationToken>()).Returns([current]);

        var result = await CreateHandler().Handle(new SetCurrentSeasonCommand(deleted.Id), CancellationToken.None);

        result.Error.Should().Be(Errors.Season.Deleted);
        current.IsCurrent.Should().BeTrue();
        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_WhenLeagueIsBusy_ShouldFailWithoutLoadingSeasons()
    {
        var season = Season.Create(_leagueId, "2025-2026").Value;
        ArrangeSeasons(season);
        _aggregateLock.AcquireLeaguesAsync(Arg.Any<IEnumerable<LeagueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(AppErrors.Locking.ResourceBusy));

        var result = await CreateHandler().Handle(new SetCurrentSeasonCommand(season.Id), CancellationToken.None);

        result.Error.Should().Be(AppErrors.Locking.ResourceBusy);
        season.IsCurrent.Should().BeFalse();
        await _seasonRepository.DidNotReceiveWithAnyArgs().GetByLeagueIdAsync(default!, default);
    }

    private void ArrangeSeasons(params Season[] seasons)
    {
        foreach (var season in seasons)
        {
            _seasonRepository.GetLeagueIdIncludingDeletedAsync(season.Id, Arg.Any<CancellationToken>()).Returns(_leagueId);
        }

        _seasonRepository.GetByLeagueIdAsync(_leagueId, Arg.Any<CancellationToken>()).Returns(seasons.ToList());
    }

    private SetCurrentSeasonCommandHandler CreateHandler() =>
        new(_seasonRepository, _aggregateLock, new CurrentSeasonSwitch(_unitOfWork));
}
