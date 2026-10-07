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
    public void ReleaseCurrent_ShouldReleasePreviousSeasonAndRequirePersisting()
    {
        var previous = CreateSeason("2024/2025");
        previous.MarkAsCurrent().IsSuccess.Should().BeTrue();
        var next = CreateSeason("2025/2026");

        var result = LeagueSeasons.ReleaseCurrent([previous, next], next);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeTrue();
        previous.IsCurrent.Should().BeFalse();
        next.IsCurrent.Should().BeFalse();
    }

    [Fact]
    public void ReleaseCurrent_WithoutCurrentSeason_ShouldReleaseNothing()
    {
        var first = CreateSeason("2024/2025");
        var next = CreateSeason("2025/2026");

        var result = LeagueSeasons.ReleaseCurrent([first, next], next);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeFalse();
    }

    [Fact]
    public void ReleaseCurrent_WhenNewSeasonIsAlreadyCurrent_ShouldReleaseOnlyOtherCurrentSeasons()
    {
        var stray = CreateSeason("2024/2025");
        stray.MarkAsCurrent().IsSuccess.Should().BeTrue();
        var current = CreateSeason("2025/2026");
        current.MarkAsCurrent().IsSuccess.Should().BeTrue();

        var result = LeagueSeasons.ReleaseCurrent([stray, current], current);

        result.Value.Should().BeTrue();
        stray.IsCurrent.Should().BeFalse();
        current.IsCurrent.Should().BeTrue();
    }

    [Fact]
    public void ReleaseCurrent_WithSeasonOfAnotherLeague_ShouldFailWithoutChanges()
    {
        var previous = CreateSeason("2024/2025");
        previous.MarkAsCurrent().IsSuccess.Should().BeTrue();
        var otherLeagueSeason = SeasonAggregate.Create(LeagueId.New(), "2025/2026").Value;

        var result = LeagueSeasons.ReleaseCurrent([previous, otherLeagueSeason], otherLeagueSeason);

        result.Error.Should().Be(Errors.Season.InconsistentHierarchy);
        previous.IsCurrent.Should().BeTrue();
    }

    [Fact]
    public void ReleaseCurrent_WithSeasonOutsideTheList_ShouldFail()
    {
        var listed = CreateSeason("2024/2025");
        listed.MarkAsCurrent().IsSuccess.Should().BeTrue();
        var notListed = CreateSeason("2025/2026");

        var result = LeagueSeasons.ReleaseCurrent([listed], notListed);

        result.Error.Should().Be(Errors.Season.InconsistentHierarchy);
        listed.IsCurrent.Should().BeTrue();
    }

    [Fact]
    public void MakeCurrent_ShouldMarkSeasonAndBeIdempotent()
    {
        var season = CreateSeason("2025/2026");

        LeagueSeasons.MakeCurrent(season).IsSuccess.Should().BeTrue();
        LeagueSeasons.MakeCurrent(season).IsSuccess.Should().BeTrue();

        season.IsCurrent.Should().BeTrue();
    }

    [Fact]
    public void MakeCurrent_OnDeletedSeason_ShouldFail()
    {
        var season = CreateSeason("2025/2026");
        season.Delete();

        LeagueSeasons.MakeCurrent(season).Error.Should().Be(Errors.Season.Deleted);
    }

    private static SeasonAggregate CreateSeason(string name) =>
        SeasonAggregate.Create(LeagueId, name).Value;
}
