using FluentAssertions;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.Services;
using SeasonAggregate = Sporeo.Fixtures.Domain.Seasons.Season;

namespace Sporeo.Fixtures.Domain.Tests.Seasons;

public class LeagueSeasonsTests
{
    private static readonly LeagueId LeagueId = LeagueId.FromValue(Guid.Parse("22222222-2222-2222-2222-222222222222"));

    [Fact]
    public void SwitchCurrent_ShouldMakeNewSeasonTheOnlyCurrentOne()
    {
        var previous = CreateSeason("2024/2025");
        previous.MarkAsCurrent().IsSuccess.Should().BeTrue();
        var next = CreateSeason("2025/2026");

        var result = LeagueSeasons.SwitchCurrent([previous, next], next);

        result.IsSuccess.Should().BeTrue();
        previous.IsCurrent.Should().BeFalse();
        next.IsCurrent.Should().BeTrue();
    }

    [Fact]
    public void SwitchCurrent_WhenAlreadyCurrent_ShouldClearOtherCurrentSeasons()
    {
        var stray = CreateSeason("2024/2025");
        stray.MarkAsCurrent().IsSuccess.Should().BeTrue();
        var current = CreateSeason("2025/2026");
        current.MarkAsCurrent().IsSuccess.Should().BeTrue();

        var result = LeagueSeasons.SwitchCurrent([stray, current], current);

        result.IsSuccess.Should().BeTrue();
        stray.IsCurrent.Should().BeFalse();
        current.IsCurrent.Should().BeTrue();
    }

    [Fact]
    public void SwitchCurrent_WithSeasonOfAnotherLeague_ShouldFailWithoutChanges()
    {
        var previous = CreateSeason("2024/2025");
        previous.MarkAsCurrent().IsSuccess.Should().BeTrue();
        var otherLeagueSeason = SeasonAggregate.Create(LeagueId.New(), "2025/2026").Value;

        var result = LeagueSeasons.SwitchCurrent([previous, otherLeagueSeason], otherLeagueSeason);

        result.Error.Should().Be(Errors.Season.InconsistentHierarchy);
        previous.IsCurrent.Should().BeTrue();
        otherLeagueSeason.IsCurrent.Should().BeFalse();
    }

    [Fact]
    public void SwitchCurrent_WithSeasonOutsideTheList_ShouldFail()
    {
        var listed = CreateSeason("2024/2025");
        var notListed = CreateSeason("2025/2026");

        var result = LeagueSeasons.SwitchCurrent([listed], notListed);

        result.Error.Should().Be(Errors.Season.InconsistentHierarchy);
        notListed.IsCurrent.Should().BeFalse();
    }

    private static SeasonAggregate CreateSeason(string name) =>
        SeasonAggregate.Create(LeagueId, name).Value;
}
