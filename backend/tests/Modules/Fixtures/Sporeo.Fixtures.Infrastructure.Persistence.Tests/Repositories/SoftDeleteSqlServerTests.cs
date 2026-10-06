using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.QueryFilters;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Application.Leagues.Commands.DeleteLeague;
using Sporeo.Fixtures.Application.Seasons.Data;
using Sporeo.Fixtures.Application.Venues.Commands.DeleteVenue;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

[Collection(SqlServerCollection.Name)]
public sealed class SoftDeleteSqlServerTests
{
    private const string DatabaseName = "SporeoFixturesSoftDeleteTests";

    [Fact]
    public async Task DeleteLeagueCommand_ShouldCascadeAtomicallyAndBeIdempotent()
    {
        await using var provider = await SqlServerTestDatabase.CreateInitializedProviderAsync(DatabaseName);

        LeagueId leagueId;
        Fixture leagueFixture, seasonFixture, otherFixture;
        Season season;

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var sport = Sport.Create("Football").Value;
            var league = League.CreateFromProvider(sport.Id, "Premier League", "England", "provider", "league-1").Value;
            var otherLeague = League.CreateManually(sport.Id, "Championship", "England").Value;
            season = Season.Create(league.Id, "2025/26").Value;
            leagueFixture = Fixture.CreateManually(sport.Id, league.Id, null, "A vs B", DateTimeOffset.UtcNow.AddDays(5)).Value;
            seasonFixture = Fixture.CreateManually(sport.Id, null, season.Id, "C vs D", DateTimeOffset.UtcNow.AddDays(6)).Value;
            otherFixture = Fixture.CreateManually(sport.Id, otherLeague.Id, null, "E vs F", DateTimeOffset.UtcNow.AddDays(7)).Value;

            db.AddRange(sport, league, otherLeague, season, leagueFixture, seasonFixture, otherFixture);
            await db.SaveChangesAsync();
            leagueId = league.Id;
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();

            (await sender.Send(new DeleteLeagueCommand(leagueId))).IsSuccess.Should().BeTrue();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();

            (await sender.Send(new DeleteLeagueCommand(leagueId))).IsSuccess.Should().BeTrue();

            var missingId = LeagueId.New();
            (await sender.Send(new DeleteLeagueCommand(missingId))).Error.Should().Be(Errors.League.NotFound(missingId));
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();

            var league = await db.Leagues.IncludeSoftDeleted().SingleAsync(l => l.Id == leagueId);
            league.IsDeleted.Should().BeTrue();
            league.IsMonitored.Should().BeFalse();
            league.DeletedOn.Should().NotBeNull();

            (await db.Seasons.IncludeSoftDeleted().SingleAsync(s => s.Id == season.Id)).IsDeleted.Should().BeTrue();

            var fixtures = await db.Fixtures.IncludeSoftDeleted().ToDictionaryAsync(f => f.Id);
            fixtures[leagueFixture.Id].IsDeleted.Should().BeTrue();
            fixtures[leagueFixture.Id].DeletedOn.Should().NotBeNull();
            fixtures[seasonFixture.Id].IsDeleted.Should().BeTrue();
            fixtures[otherFixture.Id].IsDeleted.Should().BeFalse();
        }
    }

    [Fact]
    public async Task DeleteVenueCommand_ShouldUnassignOnlyUpcomingFixtures()
    {
        await using var provider = await SqlServerTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_Venue");

        Venue venue;
        Fixture upcoming, past, finished;

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var sport = Sport.Create("Football").Value;
            venue = Venue.CreateManually("Stadium").Value;
            upcoming = Fixture.CreateManually(sport.Id, null, null, "Upcoming", DateTimeOffset.UtcNow.AddDays(3)).Value;
            past = Fixture.CreateManually(sport.Id, null, null, "Past", DateTimeOffset.UtcNow.AddDays(-3)).Value;
            finished = Fixture.CreateManually(sport.Id, null, null, "Finished", DateTimeOffset.UtcNow.AddDays(3)).Value;
            foreach (var fixture in new[] { upcoming, past, finished })
                fixture.AssignVenue(venue.Id).IsSuccess.Should().BeTrue();
            finished.ChangeStatus(FixtureStatus.Finished).IsSuccess.Should().BeTrue();

            db.AddRange(sport, venue, upcoming, past, finished);
            await db.SaveChangesAsync();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();

            (await sender.Send(new DeleteVenueCommand(venue.Id))).IsSuccess.Should().BeTrue();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();

            (await db.Venues.IncludeSoftDeleted().SingleAsync(v => v.Id == venue.Id)).IsDeleted.Should().BeTrue();

            var fixtures = await db.Fixtures.ToDictionaryAsync(f => f.Id);
            fixtures[upcoming.Id].VenueId.Should().BeNull();
            fixtures[past.Id].VenueId.Should().Be(venue.Id);
            fixtures[finished.Id].VenueId.Should().Be(venue.Id);
        }
    }

    [Fact]
    public async Task SyncLookups_ShouldReturnSoftDeletedProviderIdsAndSeasonNames()
    {
        await using var provider = await SqlServerTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_Lookups");

        League league;

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var sport = Sport.Create("Football").Value;
            league = League.CreateManually(sport.Id, "Premier League", "England").Value;
            var deletedSeason = Season.Create(league.Id, "2024/25").Value;
            var activeSeason = Season.Create(league.Id, "2025/26").Value;
            var deletedVenue = Venue.CreateFromProvider("Old", "provider", "venue-1").Value;
            var activeVenue = Venue.CreateFromProvider("New", "provider", "venue-2").Value;
            var startDate = DateTimeOffset.UtcNow.AddDays(1);
            var deletedFixture = Fixture.CreateFromProvider(sport.Id, league.Id, null, "A vs B", startDate, "provider", "fixture-1").Value;
            var activeFixture = Fixture.CreateFromProvider(sport.Id, league.Id, null, "C vs D", startDate, "provider", "fixture-2").Value;

            deletedSeason.Delete();
            deletedVenue.Delete();
            deletedFixture.Delete();

            db.AddRange(sport, league, deletedSeason, activeSeason, deletedVenue, activeVenue, deletedFixture, activeFixture);
            await db.SaveChangesAsync();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var fixtureRepository = scope.ServiceProvider.GetRequiredService<IFixtureRepository>();
            var venueRepository = scope.ServiceProvider.GetRequiredService<IVenueRepository>();
            var seasonRepository = scope.ServiceProvider.GetRequiredService<ISeasonRepository>();

            (await fixtureRepository.GetDeletedExternalProviderIdsAsync("provider", ["fixture-1", "fixture-2", "fixture-3"]))
                .Should().BeEquivalentTo(["fixture-1"]);
            (await venueRepository.GetDeletedExternalProviderIdsAsync("provider", ["venue-1", "venue-2"]))
                .Should().BeEquivalentTo(["venue-1"]);
            (await seasonRepository.GetDeletedNamesByLeagueIdAsync(league.Id))
                .Should().BeEquivalentTo(["2024/25"]);
        }
    }
}
