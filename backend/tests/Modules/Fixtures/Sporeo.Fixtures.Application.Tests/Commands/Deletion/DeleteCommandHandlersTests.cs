using FluentAssertions;
using NSubstitute;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Common.Deletion;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Fixtures.Commands.DeleteFixture;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Application.Leagues.Commands.DeleteLeague;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Seasons.Commands.DeleteSeason;
using Sporeo.Fixtures.Application.Seasons.Data;
using Sporeo.Fixtures.Application.Sports.Commands.DeleteSport;
using Sporeo.Fixtures.Application.Sports.Data;
using Sporeo.Fixtures.Application.Venues.Commands.DeleteVenue;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using AppErrors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Application.Tests.Commands.Deletion;

public sealed class DeleteCommandHandlersTests
{
    private static readonly DateTimeOffset StartDate = new(2026, 3, 1, 18, 0, 0, TimeSpan.Zero);

    private readonly ISportRepository _sportRepository = Substitute.For<ISportRepository>();
    private readonly ILeagueRepository _leagueRepository = Substitute.For<ILeagueRepository>();
    private readonly ISeasonRepository _seasonRepository = Substitute.For<ISeasonRepository>();
    private readonly IVenueRepository _venueRepository = Substitute.For<IVenueRepository>();
    private readonly IFixtureRepository _fixtureRepository = Substitute.For<IFixtureRepository>();
    private readonly ICatalogLock _catalogLock = Substitute.For<ICatalogLock>();
    private readonly CatalogDeletionCascade _cascade;

    public DeleteCommandHandlersTests()
    {
        _leagueRepository.GetBySportIdAsync(Arg.Any<SportId>(), Arg.Any<CancellationToken>()).Returns([]);
        _seasonRepository.GetByLeagueIdsAsync(Arg.Any<IReadOnlyCollection<LeagueId>>(), Arg.Any<CancellationToken>()).Returns([]);
        _fixtureRepository.GetBySportIdAsync(Arg.Any<SportId>(), Arg.Any<CancellationToken>()).Returns([]);
        _fixtureRepository.GetByLeagueIdsAsync(Arg.Any<IReadOnlyCollection<LeagueId>>(), Arg.Any<SportId?>(), Arg.Any<CancellationToken>()).Returns([]);
        _fixtureRepository.GetBySeasonIdsAsync(Arg.Any<IReadOnlyCollection<SeasonId>>(), Arg.Any<SportId?>(), Arg.Any<CancellationToken>()).Returns([]);
        _fixtureRepository.GetUpcomingByVenueIdAsync(Arg.Any<VenueId>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>()).Returns([]);

        _catalogLock.AcquireSportsAsync(Arg.Any<IEnumerable<SportId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());
        _catalogLock.AcquireLeaguesAsync(Arg.Any<IEnumerable<LeagueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());
        _catalogLock.AcquireVenuesAsync(Arg.Any<IEnumerable<VenueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        _cascade = new CatalogDeletionCascade(_leagueRepository, _seasonRepository, _fixtureRepository, _catalogLock);
    }

    [Fact]
    public async Task DeleteSport_WhenSportDoesNotExist_ShouldReturnNotFound()
    {
        var sportId = SportId.New();
        var handler = new DeleteSportCommandHandler(_sportRepository, _cascade);

        var result = await handler.Handle(new DeleteSportCommand(sportId), CancellationToken.None);

        result.Error.Should().Be(Errors.Sport.NotFound(sportId));
    }

    [Fact]
    public async Task DeleteSport_ShouldCascadeToLeagues()
    {
        var sport = Sport.Create("Football").Value;
        var league = League.CreateManually(sport.Id, "Premier League", "England").Value;
        _sportRepository.GetByIdIncludingDeletedAsync(sport.Id, Arg.Any<CancellationToken>()).Returns(sport);
        _leagueRepository.GetBySportIdAsync(sport.Id, Arg.Any<CancellationToken>()).Returns([league]);
        var handler = new DeleteSportCommandHandler(_sportRepository, _cascade);

        var result = await handler.Handle(new DeleteSportCommand(sport.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        sport.IsDeleted.Should().BeTrue();
        league.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteSport_WhenAlreadyDeleted_ShouldSucceed()
    {
        var sport = Sport.Create("Football").Value;
        sport.Delete();
        _sportRepository.GetByIdIncludingDeletedAsync(sport.Id, Arg.Any<CancellationToken>()).Returns(sport);
        var handler = new DeleteSportCommandHandler(_sportRepository, _cascade);

        var result = await handler.Handle(new DeleteSportCommand(sport.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        sport.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteLeague_WhenLeagueDoesNotExist_ShouldReturnNotFound()
    {
        var leagueId = LeagueId.New();
        var handler = new DeleteLeagueCommandHandler(_leagueRepository, _cascade);

        var result = await handler.Handle(new DeleteLeagueCommand(leagueId), CancellationToken.None);

        result.Error.Should().Be(Errors.League.NotFound(leagueId));
    }

    [Fact]
    public async Task DeleteLeague_ShouldCascadeToSeasonsAndFixtures()
    {
        var sportId = SportId.New();
        var league = League.CreateManually(sportId, "Premier League", "England").Value;
        var season = Season.Create(league.Id, "2025/2026").Value;
        var fixture = Fixture.CreateManually(sportId, league.Id, season.Id, "Home vs Away", StartDate).Value;
        _leagueRepository.GetByIdIncludingDeletedAsync(league.Id, Arg.Any<CancellationToken>()).Returns(league);
        _seasonRepository.GetByLeagueIdsAsync(Arg.Any<IReadOnlyCollection<LeagueId>>(), Arg.Any<CancellationToken>()).Returns([season]);
        _fixtureRepository.GetByLeagueIdsAsync(Arg.Any<IReadOnlyCollection<LeagueId>>(), Arg.Any<SportId?>(), Arg.Any<CancellationToken>()).Returns([fixture]);
        var handler = new DeleteLeagueCommandHandler(_leagueRepository, _cascade);

        var result = await handler.Handle(new DeleteLeagueCommand(league.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        league.IsDeleted.Should().BeTrue();
        season.IsDeleted.Should().BeTrue();
        fixture.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteSeason_WhenSeasonDoesNotExist_ShouldReturnNotFound()
    {
        var seasonId = SeasonId.New();
        var handler = new DeleteSeasonCommandHandler(_seasonRepository, _cascade);

        var result = await handler.Handle(new DeleteSeasonCommand(seasonId), CancellationToken.None);

        result.Error.Should().Be(Errors.Season.NotFound(seasonId));
    }

    [Fact]
    public async Task DeleteSeason_ShouldCascadeToFixtures()
    {
        var season = Season.Create(LeagueId.New(), "2025/2026").Value;
        var fixture = Fixture.CreateManually(SportId.New(), season.LeagueId, season.Id, "Home vs Away", StartDate).Value;
        _seasonRepository.GetByIdIncludingDeletedAsync(season.Id, Arg.Any<CancellationToken>()).Returns(season);
        _fixtureRepository.GetBySeasonIdsAsync(Arg.Any<IReadOnlyCollection<SeasonId>>(), Arg.Any<SportId?>(), Arg.Any<CancellationToken>()).Returns([fixture]);
        var handler = new DeleteSeasonCommandHandler(_seasonRepository, _cascade);

        var result = await handler.Handle(new DeleteSeasonCommand(season.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        season.IsDeleted.Should().BeTrue();
        fixture.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteVenue_WhenVenueDoesNotExist_ShouldReturnNotFound()
    {
        var venueId = VenueId.New();
        var handler = new DeleteVenueCommandHandler(_venueRepository, _fixtureRepository, _catalogLock);

        var result = await handler.Handle(new DeleteVenueCommand(venueId), CancellationToken.None);

        result.Error.Should().Be(Errors.Venue.NotFound(venueId));
    }

    [Fact]
    public async Task DeleteVenue_ShouldDeleteVenueAndUnassignUpcomingFixtures()
    {
        var venue = Venue.CreateManually("Old Trafford").Value;
        var upcomingFixture = Fixture.CreateManually(SportId.New(), null, null, "Home vs Away", DateTimeOffset.UtcNow.AddDays(7)).Value;
        upcomingFixture.AssignVenue(venue.Id);
        _venueRepository.GetByIdIncludingDeletedAsync(venue.Id, Arg.Any<CancellationToken>()).Returns(venue);
        _fixtureRepository.GetUpcomingByVenueIdAsync(venue.Id, Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns([upcomingFixture]);
        var handler = new DeleteVenueCommandHandler(_venueRepository, _fixtureRepository, _catalogLock);

        var result = await handler.Handle(new DeleteVenueCommand(venue.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        venue.IsDeleted.Should().BeTrue();
        upcomingFixture.VenueId.Should().BeNull();
        upcomingFixture.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteVenue_ShouldLetFixturesThatHaveTakenPlaceKeepTheVenue()
    {
        var venue = Venue.CreateManually("Old Trafford").Value;
        var playedFixture = Fixture.CreateManually(SportId.New(), null, null, "Home vs Away", DateTimeOffset.UtcNow.AddDays(-1)).Value;
        playedFixture.AssignVenue(venue.Id);
        _venueRepository.GetByIdIncludingDeletedAsync(venue.Id, Arg.Any<CancellationToken>()).Returns(venue);
        // Even if the candidate query returned it, the fixture itself decides to keep the venue for history.
        _fixtureRepository.GetUpcomingByVenueIdAsync(venue.Id, Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns([playedFixture]);
        var handler = new DeleteVenueCommandHandler(_venueRepository, _fixtureRepository, _catalogLock);

        var result = await handler.Handle(new DeleteVenueCommand(venue.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        venue.IsDeleted.Should().BeTrue();
        playedFixture.VenueId.Should().Be(venue.Id);
    }

    [Fact]
    public async Task DeleteVenue_WhenAlreadyDeleted_ShouldSucceed()
    {
        var venue = Venue.CreateManually("Old Trafford").Value;
        venue.Delete();
        _venueRepository.GetByIdIncludingDeletedAsync(venue.Id, Arg.Any<CancellationToken>()).Returns(venue);
        var handler = new DeleteVenueCommandHandler(_venueRepository, _fixtureRepository, _catalogLock);

        var result = await handler.Handle(new DeleteVenueCommand(venue.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        venue.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteVenue_WhenVenueIsBusy_ShouldFailWithoutDeleting()
    {
        var venue = Venue.CreateManually("Old Trafford").Value;
        _venueRepository.GetByIdIncludingDeletedAsync(venue.Id, Arg.Any<CancellationToken>()).Returns(venue);
        _catalogLock.AcquireVenuesAsync(Arg.Any<IEnumerable<VenueId>>(), Arg.Any<LockPurpose>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure(AppErrors.Locking.ResourceBusy));
        var handler = new DeleteVenueCommandHandler(_venueRepository, _fixtureRepository, _catalogLock);

        var result = await handler.Handle(new DeleteVenueCommand(venue.Id), CancellationToken.None);

        result.Error.Should().Be(AppErrors.Locking.ResourceBusy);
        venue.IsDeleted.Should().BeFalse();
        await _fixtureRepository.DidNotReceiveWithAnyArgs().GetUpcomingByVenueIdAsync(default!, default, default);
    }

    [Fact]
    public async Task DeleteFixture_WhenFixtureDoesNotExist_ShouldReturnNotFound()
    {
        var fixtureId = FixtureId.New();
        var handler = new DeleteFixtureCommandHandler(_fixtureRepository);

        var result = await handler.Handle(new DeleteFixtureCommand(fixtureId), CancellationToken.None);

        result.Error.Should().Be(Errors.Fixture.NotFound(fixtureId));
    }

    [Fact]
    public async Task DeleteFixture_ShouldBeIdempotent()
    {
        var fixture = Fixture.CreateManually(SportId.New(), null, null, "Home vs Away", StartDate).Value;
        _fixtureRepository.GetByIdIncludingDeletedAsync(fixture.Id, Arg.Any<CancellationToken>()).Returns(fixture);
        var handler = new DeleteFixtureCommandHandler(_fixtureRepository);

        var first = await handler.Handle(new DeleteFixtureCommand(fixture.Id), CancellationToken.None);
        var second = await handler.Handle(new DeleteFixtureCommand(fixture.Id), CancellationToken.None);

        first.IsSuccess.Should().BeTrue();
        second.IsSuccess.Should().BeTrue();
        fixture.IsDeleted.Should().BeTrue();
    }
}
