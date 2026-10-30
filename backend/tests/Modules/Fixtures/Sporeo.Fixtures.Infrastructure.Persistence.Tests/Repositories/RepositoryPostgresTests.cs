using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Application.Sports.Data;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Seasons.Data;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Seasons;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

[Collection(FixturesPostgresCollection.Name)]
public sealed class RepositoryPostgresTests
{
    private const string DatabaseName = "SporeoFixturesRepositoryTests";

    [Fact]
    public async Task Repositories_ShouldAddGetByIdAndHideSoftDeletedAggregates()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync(DatabaseName);

        FixtureId fixtureId;
        VenueId venueId;
        SeasonId seasonId;
        LeagueId leagueId;
        SportId sportId;

        await using (var scope = provider.CreateAsyncScope())
        {
            var fixtureRepository = scope.ServiceProvider.GetRequiredService<IFixtureRepository>();
            var venueRepository = scope.ServiceProvider.GetRequiredService<IVenueRepository>();
            var leagueRepository = scope.ServiceProvider.GetRequiredService<ILeagueRepository>();
            var seasonRepository = scope.ServiceProvider.GetRequiredService<ISeasonRepository>();
            var sportRepository = scope.ServiceProvider.GetRequiredService<ISportRepository>();
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();

            var sport = Sport.Create("Football", TestProviders.Ref("sport-1", "provider")).Value;
            var league = League.CreateFromProvider(sport.Id, "Premier League", "England", TestProviders.Ref("league-1", "provider")).Value;
            var season = Season.Create(league.Id, "2025/26").Value;
            var venue = Venue.CreateFromProvider("Stadium", TestProviders.Ref("venue-1", "provider")).Value;
            var fixture = Fixture.CreateFromProvider(
                sport.Id,
                league.Id,
                season.Id,
                "Team A vs Team B",
                new DateTimeOffset(2025, 9, 14, 15, 0, 0, TimeSpan.Zero),
                TestProviders.Ref("fixture-1", "provider")).Value;

            sportId = sport.Id;
            leagueId = league.Id;
            seasonId = season.Id;
            venueId = venue.Id;
            fixtureId = fixture.Id;

            sportRepository.Add(sport);
            leagueRepository.Add(league);
            seasonRepository.Add(season);
            venueRepository.Add(venue);
            fixtureRepository.Add(fixture);
            await db.SaveChangesAsync();

            (await sportRepository.GetByIdAsync(sport.Id)).Should().NotBeNull();
            (await leagueRepository.GetByIdAsync(league.Id)).Should().NotBeNull();
            (await seasonRepository.GetByIdAsync(season.Id)).Should().NotBeNull();
            (await venueRepository.GetByIdAsync(venue.Id)).Should().NotBeNull();
            (await fixtureRepository.GetByIdAsync(fixture.Id)).Should().NotBeNull();

            fixture.Delete().IsSuccess.Should().BeTrue();
            venue.Delete().IsSuccess.Should().BeTrue();
            season.Delete().IsSuccess.Should().BeTrue();
            league.Delete().IsSuccess.Should().BeTrue();
            sport.Delete().IsSuccess.Should().BeTrue();
            await db.SaveChangesAsync();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var fixtureRepository = scope.ServiceProvider.GetRequiredService<IFixtureRepository>();
            var venueRepository = scope.ServiceProvider.GetRequiredService<IVenueRepository>();
            var leagueRepository = scope.ServiceProvider.GetRequiredService<ILeagueRepository>();
            var seasonRepository = scope.ServiceProvider.GetRequiredService<ISeasonRepository>();
            var sportRepository = scope.ServiceProvider.GetRequiredService<ISportRepository>();

            (await fixtureRepository.GetByIdAsync(fixtureId)).Should().BeNull();
            (await venueRepository.GetByIdAsync(venueId)).Should().BeNull();
            (await seasonRepository.GetByIdAsync(seasonId)).Should().BeNull();
            (await leagueRepository.GetByIdAsync(leagueId)).Should().BeNull();
            (await sportRepository.GetByIdAsync(sportId)).Should().BeNull();
        }
    }

    [Fact]
    public async Task FixturesAndVenues_ShouldGetActiveAggregatesByIds()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync(
            $"{DatabaseName}_Batch");

        await using var scope = provider.CreateAsyncScope();
        var fixtureRepository = scope.ServiceProvider.GetRequiredService<IFixtureRepository>();
        var venueRepository = scope.ServiceProvider.GetRequiredService<IVenueRepository>();
        var sportRepository = scope.ServiceProvider.GetRequiredService<ISportRepository>();
        var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();

        var sport = Sport.Create("Football", TestProviders.Ref("sport-batch", "provider")).Value;
        var venue1 = Venue.CreateFromProvider("Stadium 1", TestProviders.Ref("venue-a", "provider")).Value;
        var venue2 = Venue.CreateFromProvider("Stadium 2", TestProviders.Ref("venue-b", "provider")).Value;
        var deletedVenue = Venue.CreateFromProvider("Old Stadium", TestProviders.Ref("venue-c", "provider")).Value;
        var fixture1 = Fixture.CreateFromProvider(
            sport.Id,
            null,
            null,
            "Match 1",
            new DateTimeOffset(2025, 9, 14, 15, 0, 0, TimeSpan.Zero),
            TestProviders.Ref("fixture-a", "provider")).Value;
        var fixture2 = Fixture.CreateFromProvider(
            sport.Id,
            null,
            null,
            "Match 2",
            new DateTimeOffset(2025, 9, 15, 15, 0, 0, TimeSpan.Zero),
            TestProviders.Ref("fixture-b", "provider")).Value;
        var deletedFixture = Fixture.CreateFromProvider(
            sport.Id,
            null,
            null,
            "Old Match",
            new DateTimeOffset(2025, 9, 16, 15, 0, 0, TimeSpan.Zero),
            TestProviders.Ref("fixture-c", "provider")).Value;
        deletedVenue.Delete();
        deletedFixture.Delete();

        sportRepository.Add(sport);
        venueRepository.Add(venue1);
        venueRepository.Add(venue2);
        venueRepository.Add(deletedVenue);
        fixtureRepository.Add(fixture1);
        fixtureRepository.Add(fixture2);
        fixtureRepository.Add(deletedFixture);
        await db.SaveChangesAsync();

        (await venueRepository.GetByIdsAsync([venue1.Id, venue2.Id, deletedVenue.Id, VenueId.New()]))
            .Select(venue => venue.Id).Should().BeEquivalentTo([venue1.Id, venue2.Id]);
        (await fixtureRepository.GetByIdsAsync([fixture1.Id, fixture2.Id, deletedFixture.Id, FixtureId.New()]))
            .Select(fixture => fixture.Id).Should().BeEquivalentTo([fixture1.Id, fixture2.Id]);

        (await venueRepository.GetByIdsAsync([])).Should().BeEmpty();
        (await fixtureRepository.GetByIdsAsync([])).Should().BeEmpty();
    }
}
