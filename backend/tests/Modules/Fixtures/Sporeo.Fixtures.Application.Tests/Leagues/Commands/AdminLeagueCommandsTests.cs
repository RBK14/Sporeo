using FluentAssertions;
using NSubstitute;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Leagues.Commands.DisableLeagueMonitoring;
using Sporeo.Fixtures.Application.Leagues.Commands.EnableLeagueMonitoring;
using Sporeo.Fixtures.Application.Leagues.Commands.UnlockLeagueForSync;
using Sporeo.Fixtures.Application.Leagues.Commands.UpdateLeagueMetadata;
using Sporeo.Fixtures.Application.Leagues.Common;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Sports.Commands.UpdateSport;
using Sporeo.Fixtures.Application.Sports.Data;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Leagues.Events;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using AppErrors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Application.Tests.Leagues.Commands;

public sealed class AdminLeagueCommandsTests
{
    private readonly ILeagueRepository _leagueRepository = Substitute.For<ILeagueRepository>();
    private readonly ISportRepository _sportRepository = Substitute.For<ISportRepository>();
    private readonly IAggregateLock _aggregateLock = Substitute.For<IAggregateLock>();
    private readonly LeagueLock _leagueLock;

    public AdminLeagueCommandsTests()
    {
        _aggregateLock.AcquireSportsAsync(Arg.Any<IEnumerable<SportId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());
        _aggregateLock.AcquireLeaguesAsync(Arg.Any<IEnumerable<LeagueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        _leagueLock = new LeagueLock(_leagueRepository, _aggregateLock);
    }

    [Fact]
    public async Task UpdateMetadata_ShouldUpdateLeagueKeepSportAndLockItFromSync()
    {
        var league = ArrangeLeague(CreateProviderLeague(isMonitored: true));
        var sportId = league.SportId;

        var result = await new UpdateLeagueMetadataCommandHandler(_leagueLock).Handle(
            new UpdateLeagueMetadataCommand(league.Id, new UpdateLeagueMetadataDto("Ekstraklasa", null)),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        league.Name.Should().Be("Ekstraklasa");
        league.Country.Should().BeNull();
        league.SportId.Should().Be(sportId);
        league.IsManuallyEdited.Should().BeTrue();
    }

    [Fact]
    public async Task UpdateMetadata_ShouldLockLeagueBeforeLoadingIt()
    {
        var league = ArrangeLeague(CreateProviderLeague(isMonitored: true));

        await new UpdateLeagueMetadataCommandHandler(_leagueLock).Handle(
            new UpdateLeagueMetadataCommand(league.Id, new UpdateLeagueMetadataDto("Ekstraklasa", "Poland")),
            CancellationToken.None);

        Received.InOrder(() =>
        {
            _aggregateLock.AcquireLeaguesAsync(
                Arg.Is<IEnumerable<LeagueId>>(ids => ids.Single() == league.Id),
                LockPurpose.AdminCommand,
                Arg.Any<CancellationToken>());
            _leagueRepository.GetByIdIncludingDeletedAsync(league.Id, Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task UpdateMetadata_WhenLeagueIsBusy_ShouldFailWithoutLoading()
    {
        var league = ArrangeLeague(CreateProviderLeague(isMonitored: true));
        _aggregateLock.AcquireLeaguesAsync(Arg.Any<IEnumerable<LeagueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(AppErrors.Locking.ResourceBusy));

        var result = await new UpdateLeagueMetadataCommandHandler(_leagueLock).Handle(
            new UpdateLeagueMetadataCommand(league.Id, new UpdateLeagueMetadataDto("Ekstraklasa", null)),
            CancellationToken.None);

        result.Error.Should().Be(AppErrors.Locking.ResourceBusy);
        await _leagueRepository.DidNotReceiveWithAnyArgs().GetByIdIncludingDeletedAsync(default!, default);
    }

    [Fact]
    public async Task UpdateMetadata_OnDeletedLeague_ShouldReturnDeleted()
    {
        var league = CreateProviderLeague(isMonitored: true);
        league.Delete();
        ArrangeLeague(league);

        var result = await new UpdateLeagueMetadataCommandHandler(_leagueLock).Handle(
            new UpdateLeagueMetadataCommand(league.Id, new UpdateLeagueMetadataDto("Ekstraklasa", null)),
            CancellationToken.None);

        result.Error.Should().Be(Errors.League.Deleted);
    }

    [Fact]
    public async Task UpdateMetadata_WhenLeagueDoesNotExist_ShouldReturnNotFound()
    {
        var leagueId = LeagueId.New();

        var result = await new UpdateLeagueMetadataCommandHandler(_leagueLock).Handle(
            new UpdateLeagueMetadataCommand(leagueId, new UpdateLeagueMetadataDto("Ekstraklasa", null)),
            CancellationToken.None);

        result.Error.Should().Be(Errors.League.NotFound(leagueId));
    }

    [Fact]
    public async Task DisableMonitoring_ShouldBeIdempotent()
    {
        var league = ArrangeLeague(CreateProviderLeague(isMonitored: true));
        var handler = new DisableLeagueMonitoringCommandHandler(_leagueLock);

        var first = await handler.Handle(new DisableLeagueMonitoringCommand(league.Id), CancellationToken.None);
        var second = await handler.Handle(new DisableLeagueMonitoringCommand(league.Id), CancellationToken.None);

        first.IsSuccess.Should().BeTrue();
        second.IsSuccess.Should().BeTrue();
        league.IsMonitored.Should().BeFalse();
    }

    [Fact]
    public async Task EnableMonitoring_ShouldRaiseInitialSyncEventOnlyOnce()
    {
        var league = ArrangeLeague(CreateProviderLeague(isMonitored: false));
        var handler = new EnableLeagueMonitoringCommandHandler(_leagueLock);

        var first = await handler.Handle(new EnableLeagueMonitoringCommand(league.Id), CancellationToken.None);
        var second = await handler.Handle(new EnableLeagueMonitoringCommand(league.Id), CancellationToken.None);

        first.IsSuccess.Should().BeTrue();
        second.IsSuccess.Should().BeTrue();
        league.IsMonitored.Should().BeTrue();
        league.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<LeagueMonitoringEnabledDomainEvent>();
    }

    [Fact]
    public async Task EnableMonitoring_ForManuallyCreatedLeague_ShouldReturnNotLinkedToProvider()
    {
        var league = ArrangeLeague(League.CreateManually(SportId.New(), "Local League", null).Value);

        var result = await new EnableLeagueMonitoringCommandHandler(_leagueLock)
            .Handle(new EnableLeagueMonitoringCommand(league.Id), CancellationToken.None);

        result.Error.Should().Be(Errors.League.NotLinkedToProvider);
        league.IsMonitored.Should().BeFalse();
    }

    [Fact]
    public async Task DisableMonitoring_OnDeletedLeague_ShouldSucceed()
    {
        var league = CreateProviderLeague(isMonitored: true);
        league.Delete();
        ArrangeLeague(league);

        var result = await new DisableLeagueMonitoringCommandHandler(_leagueLock)
            .Handle(new DisableLeagueMonitoringCommand(league.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        league.IsMonitored.Should().BeFalse();
    }

    [Fact]
    public async Task Unlock_ShouldClearManualEditFlag()
    {
        var league = CreateProviderLeague(isMonitored: true);
        league.UpdateManually("Renamed", null);
        ArrangeLeague(league);

        var result = await new UnlockLeagueForSyncCommandHandler(_leagueLock)
            .Handle(new UnlockLeagueForSyncCommand(league.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        league.IsManuallyEdited.Should().BeFalse();
    }

    [Fact]
    public async Task Unlock_ForManuallyCreatedLeague_ShouldReturnNotLinkedToProvider()
    {
        var league = ArrangeLeague(League.CreateManually(SportId.New(), "Local League", null).Value);

        var result = await new UnlockLeagueForSyncCommandHandler(_leagueLock)
            .Handle(new UnlockLeagueForSyncCommand(league.Id), CancellationToken.None);

        result.Error.Should().Be(Errors.League.NotLinkedToProvider);
        league.IsManuallyEdited.Should().BeTrue();
    }

    [Fact]
    public async Task UpdateSport_ShouldRenameSportUnderSportLock()
    {
        var sport = Sport.Create("Soccer", TestProviders.Ref("sport-1", "thesportsdb")).Value;
        _sportRepository.GetByIdIncludingDeletedAsync(sport.Id, Arg.Any<CancellationToken>()).Returns(sport);

        var result = await new UpdateSportCommandHandler(_sportRepository, _catalogLock)
            .Handle(new UpdateSportCommand(sport.Id, new UpdateSportDto("Football")), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        sport.Name.Should().Be("Football");
        Received.InOrder(() =>
        {
            _aggregateLock.AcquireSportsAsync(
                Arg.Is<IEnumerable<SportId>>(ids => ids.Single() == sport.Id),
                LockPurpose.AdminCommand,
                Arg.Any<CancellationToken>());
            _sportRepository.GetByIdIncludingDeletedAsync(sport.Id, Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task UpdateSport_OnDeletedSport_ShouldReturnDeleted()
    {
        var sport = Sport.Create("Soccer").Value;
        sport.Delete();
        _sportRepository.GetByIdIncludingDeletedAsync(sport.Id, Arg.Any<CancellationToken>()).Returns(sport);

        var result = await new UpdateSportCommandHandler(_sportRepository, _catalogLock)
            .Handle(new UpdateSportCommand(sport.Id, new UpdateSportDto("Football")), CancellationToken.None);

        result.Error.Should().Be(Errors.Sport.Deleted);
        sport.Name.Should().Be("Soccer");
    }

    [Fact]
    public async Task UpdateSport_WhenSportDoesNotExist_ShouldReturnNotFound()
    {
        var sportId = SportId.New();

        var result = await new UpdateSportCommandHandler(_sportRepository, _catalogLock)
            .Handle(new UpdateSportCommand(sportId, new UpdateSportDto("Football")), CancellationToken.None);

        result.Error.Should().Be(Errors.Sport.NotFound(sportId));
    }

    private static League CreateProviderLeague(bool isMonitored)
    {
        var league = League.CreateFromProvider(
            SportId.New(),
            "Premier League",
            "England",
            TestProviders.Ref("league-1", "thesportsdb"),
            isMonitored).Value;
        league.ClearDomainEvents();
        return league;
    }

    private League ArrangeLeague(League league)
    {
        _leagueRepository.GetByIdIncludingDeletedAsync(league.Id, Arg.Any<CancellationToken>()).Returns(league);
        return league;
    }
}
