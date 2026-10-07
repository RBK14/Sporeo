using FluentAssertions;
using Mapster;
using Sporeo.Fixtures.Application.Fixtures.Commands.DeleteFixture;
using Sporeo.Fixtures.Application.Leagues.Commands.DeleteLeague;
using Sporeo.Fixtures.Application.Seasons.Commands.DeleteSeason;
using Sporeo.Fixtures.Application.Sports.Commands.DeleteSport;
using Sporeo.Fixtures.Application.Venues.Commands.DeleteVenue;
using Sporeo.Fixtures.Contracts.Fixtures.Requests;
using Sporeo.Fixtures.Contracts.Leagues.Requests;
using Sporeo.Fixtures.Contracts.Seasons.Requests;
using Sporeo.Fixtures.Contracts.Sports.Requests;
using Sporeo.Fixtures.Contracts.Venues.Requests;

namespace Sporeo.Fixtures.Api.Tests.Mappings;

public class DeleteMappingConfigTests
{
    private static readonly TypeAdapterConfig Config = CreateConfig();
    private static readonly Guid Id = Guid.Parse("44444444-4444-4444-4444-444444444444");

    private static TypeAdapterConfig CreateConfig()
    {
        var config = new TypeAdapterConfig();
        config.Scan(typeof(DependencyInjection).Assembly);
        return config;
    }

    [Fact]
    public void DeleteRequests_ShouldMapToCommandsWithTypedIds()
    {
        new DeleteSportRequest(Id).Adapt<DeleteSportCommand>(Config).SportId.Value.Should().Be(Id);
        new DeleteLeagueRequest(Id).Adapt<DeleteLeagueCommand>(Config).LeagueId.Value.Should().Be(Id);
        new DeleteSeasonRequest(Id).Adapt<DeleteSeasonCommand>(Config).SeasonId.Value.Should().Be(Id);
        new DeleteVenueRequest(Id).Adapt<DeleteVenueCommand>(Config).VenueId.Value.Should().Be(Id);
        new DeleteFixtureRequest(Id).Adapt<DeleteFixtureCommand>(Config).FixtureId.Value.Should().Be(Id);
    }
}
