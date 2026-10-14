using FluentAssertions;
using NSubstitute;
using Sporeo.BuildingBlocks.Application.Abstractions.Caching;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Catalogs.Commands.UpdateMonitoring;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Sports.Data;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using AppErrors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Application.Tests.Catalogs.Commands;

public sealed class UpdateMonitoringCommandHandlerTests
{
    private const string Provider = "thesportsdb";

    private readonly ISportRepository _sportRepository = Substitute.For<ISportRepository>();
    private readonly ILeagueRepository _leagueRepository = Substitute.For<ILeagueRepository>();
    private readonly ICatalogLock _catalogLock = Substitute.For<ICatalogLock>();
    private readonly Sport _sport = Sport.Create("Football", TestProviders.Ref("sport-1", Provider)).Value;
    private readonly League _league;

    public UpdateMonitoringCommandHandlerTests()
    {
        _league = League.CreateFromProvider(_sport.Id, "Premier League", "England", TestProviders.Ref("league-1", Provider), isMonitored: false).Value;

        _sportRepository.GetByIdsAsync(Arg.Any<IEnumerable<SportId>>(), Arg.Any<CancellationToken>()).Returns([]);
        _sportRepository.GetByExternalProviderIdsAsync(TestProviders.Key(Provider), Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>())
            .Returns([_sport]);
        _sportRepository.GetDeletedIdsAsync(Arg.Any<IEnumerable<SportId>>(), Arg.Any<CancellationToken>()).Returns([]);
        _leagueRepository.GetByIdsAsync(Arg.Any<IEnumerable<LeagueId>>(), Arg.Any<CancellationToken>()).Returns([]);
        _leagueRepository.GetByExternalProviderIdsAsync(TestProviders.Key(Provider), Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>())
            .Returns([_league]);
        _leagueRepository.GetDeletedIdsAsync(Arg.Any<IEnumerable<LeagueId>>(), Arg.Any<CancellationToken>()).Returns([]);
        _catalogLock.AcquireSportsAsync(Arg.Any<IEnumerable<SportId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());
        _catalogLock.AcquireLeaguesAsync(Arg.Any<IEnumerable<LeagueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());
    }

    [Fact]
    public async Task Handle_ShouldLockExistingSportsThenLeaguesAndApplyMonitoring()
    {
        var result = await CreateHandler().Handle(CreateCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _league.IsMonitored.Should().BeTrue();
        Received.InOrder(() =>
        {
            _catalogLock.AcquireSportsAsync(
                Arg.Is<IEnumerable<SportId>>(ids => ids.Single() == _sport.Id),
                LockPurpose.AdminCommand,
                Arg.Any<CancellationToken>());
            _catalogLock.AcquireLeaguesAsync(
                Arg.Is<IEnumerable<LeagueId>>(ids => ids.Single() == _league.Id),
                LockPurpose.AdminCommand,
                Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task Handle_WhenSportIsBusy_ShouldFailWithoutChangingLeagues()
    {
        _catalogLock.AcquireSportsAsync(Arg.Any<IEnumerable<SportId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(AppErrors.Locking.ResourceBusy));

        var result = await CreateHandler().Handle(CreateCommand(), CancellationToken.None);

        result.Error.Should().Be(AppErrors.Locking.ResourceBusy);
        _league.IsMonitored.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_WhenSportWasDeletedAfterItWasResolved_ShouldFailWithoutChangingLeagues()
    {
        _sportRepository.GetDeletedIdsAsync(Arg.Any<IEnumerable<SportId>>(), Arg.Any<CancellationToken>())
            .Returns([_sport.Id]);

        var result = await CreateHandler().Handle(CreateCommand(), CancellationToken.None);

        result.Error.Should().Be(Errors.Sport.Deleted);
        _league.IsMonitored.Should().BeFalse();
        _leagueRepository.DidNotReceive().Add(Arg.Any<League>());
    }

    [Fact]
    public async Task Handle_WhenLeagueIsBusy_ShouldFailWithoutChangingIt()
    {
        _catalogLock.AcquireLeaguesAsync(Arg.Any<IEnumerable<LeagueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(AppErrors.Locking.ResourceBusy));

        var result = await CreateHandler().Handle(CreateCommand(), CancellationToken.None);

        result.Error.Should().Be(AppErrors.Locking.ResourceBusy);
        _league.IsMonitored.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_WhenLeagueWasDeletedAfterItWasResolved_ShouldFailWithoutChangingIt()
    {
        _leagueRepository.GetDeletedIdsAsync(Arg.Any<IEnumerable<LeagueId>>(), Arg.Any<CancellationToken>())
            .Returns([_league.Id]);

        var result = await CreateHandler().Handle(CreateCommand(), CancellationToken.None);

        result.Error.Should().Be(Errors.League.Deleted);
        _league.IsMonitored.Should().BeFalse();
        _league.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WhenExistingLeagueBelongsToAnotherSport_ShouldFailWithoutChangingIt()
    {
        var otherSport = Sport.Create("Basketball", TestProviders.Ref("sport-2", Provider)).Value;
        _sportRepository.GetByExternalProviderIdsAsync(TestProviders.Key(Provider), Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>())
            .Returns([otherSport]);
        var command = new UpdateMonitoringCommand(
            [new UpdateMonitoringSportDto(null, "sport-2", Provider, [new UpdateMonitoringLeagueDto(null, "league-1", Provider, true)])]);

        var result = await CreateHandler().Handle(command, CancellationToken.None);

        result.Error.Should().Be(Errors.League.InconsistentHierarchy);
        _league.IsMonitored.Should().BeFalse();
        _league.DomainEvents.Should().BeEmpty();
    }

    [Theory]
    [InlineData("TheSportsDB")]
    [InlineData("unknown-provider")]
    public async Task Handle_WithUnknownProviderKey_ShouldFailWithoutChangingAnything(string providerKey)
    {
        var command = new UpdateMonitoringCommand(
            [new UpdateMonitoringSportDto(null, "sport-1", providerKey, [new UpdateMonitoringLeagueDto(null, "league-1", providerKey, true)])]);

        var result = await CreateHandler().Handle(command, CancellationToken.None);

        result.Error.Should().Be(AppErrors.Catalog.UnknownProvider);
        _league.IsMonitored.Should().BeFalse();
        await _sportRepository.DidNotReceiveWithAnyArgs().GetByExternalProviderIdsAsync(default!, default!, default);
    }

    private static UpdateMonitoringCommand CreateCommand() =>
        new([new UpdateMonitoringSportDto(null, "sport-1", Provider, [new UpdateMonitoringLeagueDto(null, "league-1", Provider, true)])]);

    private UpdateMonitoringCommandHandler CreateHandler() =>
        new(_sportRepository, _leagueRepository, Substitute.For<ICacheService>(), _catalogLock);
}
