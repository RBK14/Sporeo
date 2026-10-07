using FluentAssertions;
using NSubstitute;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Seasons.Commands.EnsureSeasonsForSync;
using Sporeo.Fixtures.Application.Seasons.Data;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using AppErrors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Application.Tests.Seasons.Commands;

public sealed class EnsureSeasonsForSyncCommandHandlerTests
{
    private readonly LeagueId _leagueId = LeagueId.New();
    private readonly ISeasonRepository _seasonRepository = Substitute.For<ISeasonRepository>();
    private readonly ILeagueRepository _leagueRepository = Substitute.For<ILeagueRepository>();
    private readonly ICatalogLock _catalogLock = Substitute.For<ICatalogLock>();

    public EnsureSeasonsForSyncCommandHandlerTests()
    {
        _seasonRepository.GetByLeagueIdAsync(_leagueId, Arg.Any<CancellationToken>()).Returns([]);
        _seasonRepository.GetDeletedNamesByLeagueIdAsync(_leagueId, Arg.Any<CancellationToken>())
            .Returns(new HashSet<string>());
        _leagueRepository.GetByIdAsync(_leagueId, Arg.Any<CancellationToken>())
            .Returns(League.CreateManually(SportId.New(), "Premier League", null).Value);
        _catalogLock.AcquireLeaguesAsync(Arg.Any<IEnumerable<LeagueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());
    }

    [Fact]
    public async Task Handle_WithDeletedSeasonName_ShouldNotRecreateOrMapIt()
    {
        _seasonRepository.GetDeletedNamesByLeagueIdAsync(_leagueId, Arg.Any<CancellationToken>())
            .Returns(new HashSet<string> { "2024-2025" });

        var result = await CreateHandler().Handle(
            new EnsureSeasonsForSyncCommand(
                _leagueId,
                ["2024-2025", "2025-2026"],
                DateTimeOffset.UtcNow.AddDays(1),
                "2024-2025"),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Keys.Should().BeEquivalentTo(["2025-2026"]);
        _seasonRepository.Received(1).Add(Arg.Is<Season>(season => season.Name == "2025-2026"));
        _seasonRepository.DidNotReceive().Add(Arg.Is<Season>(season => season.Name == "2024-2025"));
        await _catalogLock.Received(1).AcquireLeaguesAsync(
            Arg.Is<IEnumerable<LeagueId>>(ids => ids.Single() == _leagueId),
            LockPurpose.Synchronization,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenLeagueWasDeletedBeforeLockWasAcquired_ShouldFailWithoutCreatingSeasons()
    {
        _leagueRepository.GetByIdAsync(_leagueId, Arg.Any<CancellationToken>()).Returns((League?)null);

        var result = await CreateHandler().Handle(
            new EnsureSeasonsForSyncCommand(_leagueId, ["2025-2026"], null, null),
            CancellationToken.None);

        result.Error.Should().Be(Errors.League.NotFound(_leagueId));
        _seasonRepository.DidNotReceive().Add(Arg.Any<Season>());
    }

    [Fact]
    public async Task Handle_WhenLeagueIsBusy_ShouldFailWithoutCreatingSeasons()
    {
        _catalogLock.AcquireLeaguesAsync(Arg.Any<IEnumerable<LeagueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(AppErrors.Locking.ResourceBusy));

        var result = await CreateHandler().Handle(
            new EnsureSeasonsForSyncCommand(_leagueId, ["2025-2026"], null, null),
            CancellationToken.None);

        result.Error.Should().Be(AppErrors.Locking.ResourceBusy);
        _seasonRepository.DidNotReceive().Add(Arg.Any<Season>());
    }

    private EnsureSeasonsForSyncCommandHandler CreateHandler() =>
        new(_seasonRepository, _leagueRepository, _catalogLock);
}
