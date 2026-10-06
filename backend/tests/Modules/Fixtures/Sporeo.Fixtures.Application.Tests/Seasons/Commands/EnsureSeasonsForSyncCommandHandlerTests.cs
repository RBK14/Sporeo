using FluentAssertions;
using NSubstitute;
using Sporeo.Fixtures.Application.Seasons.Commands.EnsureSeasonsForSync;
using Sporeo.Fixtures.Application.Seasons.Data;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons;

namespace Sporeo.Fixtures.Application.Tests.Seasons.Commands;

public sealed class EnsureSeasonsForSyncCommandHandlerTests
{
    [Fact]
    public async Task Handle_WithDeletedSeasonName_ShouldNotRecreateOrMapIt()
    {
        var leagueId = LeagueId.New();
        var seasonRepository = Substitute.For<ISeasonRepository>();
        seasonRepository.GetByLeagueIdAsync(leagueId, Arg.Any<CancellationToken>()).Returns([]);
        seasonRepository.GetDeletedNamesByLeagueIdAsync(leagueId, Arg.Any<CancellationToken>())
            .Returns(new HashSet<string> { "2024-2025" });
        var handler = new EnsureSeasonsForSyncCommandHandler(seasonRepository);

        var result = await handler.Handle(
            new EnsureSeasonsForSyncCommand(
                leagueId,
                ["2024-2025", "2025-2026"],
                DateTimeOffset.UtcNow.AddDays(1),
                "2024-2025"),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Keys.Should().BeEquivalentTo(["2025-2026"]);
        seasonRepository.Received(1).Add(Arg.Is<Season>(season => season.Name == "2025-2026"));
        seasonRepository.DidNotReceive().Add(Arg.Is<Season>(season => season.Name == "2024-2025"));
    }
}
