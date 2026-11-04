using FluentAssertions;
using NSubstitute;
using Sporeo.BuildingBlocks.Application.Abstractions.Caching;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Catalogs.Abstractions;
using Sporeo.Fixtures.Application.Catalogs.Commands.UpdateMonitoring;
using Sporeo.Fixtures.Application.Catalogs.Common;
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
    private readonly IAggregateLock _aggregateLock = Substitute.For<IAggregateLock>();
    private readonly ICacheService _cacheService = Substitute.For<ICacheService>();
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
        _aggregateLock.AcquireSportsAsync(Arg.Any<IEnumerable<SportId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());
        _aggregateLock.AcquireLeaguesAsync(Arg.Any<IEnumerable<LeagueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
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
            _aggregateLock.AcquireSportsAsync(
                Arg.Is<IEnumerable<SportId>>(ids => ids.Single() == _sport.Id),
                LockPurpose.AdminCommand,
                Arg.Any<CancellationToken>());
            _aggregateLock.AcquireLeaguesAsync(
                Arg.Is<IEnumerable<LeagueId>>(ids => ids.Single() == _league.Id),
                LockPurpose.AdminCommand,
                Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task Handle_WhenSportIsBusy_ShouldFailWithoutChangingLeagues()
    {
        _aggregateLock.AcquireSportsAsync(Arg.Any<IEnumerable<SportId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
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
        _aggregateLock.AcquireLeaguesAsync(Arg.Any<IEnumerable<LeagueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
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

    [Fact]
    public async Task Handle_WhenNewLeagueBelongsToAnotherSportInTheCatalog_ShouldFailWithoutAddingIt()
    {
        CacheReturnsCatalog(new ExternalProviderLeagueDto("league-2", TestProviders.Key(Provider), "Basketball", "NBA", null));
        var command = new UpdateMonitoringCommand(
            [new UpdateMonitoringSportDto(null, "sport-1", Provider, [new UpdateMonitoringLeagueDto(null, "league-2", Provider, true)])]);

        var result = await CreateHandler().Handle(command, CancellationToken.None);

        result.Error.Should().Be(Errors.League.InconsistentHierarchy);
        _leagueRepository.DidNotReceive().Add(Arg.Any<League>());
    }

    [Fact]
    public async Task Handle_WhenNewLeagueBelongsToTheRequestedSport_ShouldAddItUnderThatSport()
    {
        CacheReturnsCatalog(new ExternalProviderLeagueDto("league-2", TestProviders.Key(Provider), "Football", "La Liga", "Spain"));
        var command = new UpdateMonitoringCommand(
            [new UpdateMonitoringSportDto(null, "sport-1", Provider, [new UpdateMonitoringLeagueDto(null, "league-2", Provider, true)])]);

        var result = await CreateHandler().Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _leagueRepository.Received(1).Add(Arg.Is<League>(league => league.SportId == _sport.Id && league.Name == "La Liga"));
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

    private void CacheReturnsCatalog(params ExternalProviderLeagueDto[] leagues)
    {
        _cacheService.GetAsync<List<ExternalProviderSportDto>>(CatalogCacheKeys.SportsKey(TestProviders.Key(Provider)), Arg.Any<CancellationToken>())
            .Returns(
            [
                new ExternalProviderSportDto("sport-1", TestProviders.Key(Provider), "Football"),
                new ExternalProviderSportDto("sport-2", TestProviders.Key(Provider), "Basketball")
            ]);
        _cacheService.GetAsync<List<ExternalProviderLeagueDto>>(CatalogCacheKeys.LeaguesKey(TestProviders.Key(Provider)), Arg.Any<CancellationToken>())
            .Returns([.. leagues]);
    }

    private UpdateMonitoringCommandHandler CreateHandler() =>
        new(_sportRepository, _leagueRepository, _cacheService, _aggregateLock);
}
