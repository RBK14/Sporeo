using FluentAssertions;
using Mapster;
using Sporeo.Fixtures.Application.Fixtures.Commands.CreateFixture;
using Sporeo.Fixtures.Application.Fixtures.Commands.UpdateFixtureMetadata;
using Sporeo.Fixtures.Application.Leagues.Commands.UpdateLeagueMetadata;
using Sporeo.Fixtures.Application.Seasons.Commands.SetCurrentSeason;
using Sporeo.Fixtures.Application.Sports.Commands.UpdateSport;
using Sporeo.Fixtures.Application.Venues.Commands.CreateVenue;
using Sporeo.Fixtures.Application.Venues.Commands.RetryVenueGeocoding;
using Sporeo.Fixtures.Application.Venues.Commands.UpdateVenueCoordinates;
using Sporeo.Fixtures.Application.Venues.Commands.UpdateVenueMetadata;
using Sporeo.Fixtures.Contracts.Fixtures.Requests;
using Sporeo.Fixtures.Contracts.Leagues.Requests;
using Sporeo.Fixtures.Contracts.Seasons.Requests;
using Sporeo.Fixtures.Contracts.Sports.Requests;
using Sporeo.Fixtures.Contracts.Venues.Requests;
using Sporeo.Fixtures.Contracts.Venues.Responses;

namespace Sporeo.Fixtures.Api.Tests.Mappings;

public class AdminCommandMappingConfigTests
{
    private static readonly TypeAdapterConfig Config = CreateConfig();
    private static readonly Guid Id = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly DateTimeOffset StartDate = new(2026, 11, 1, 18, 0, 0, TimeSpan.Zero);

    private static TypeAdapterConfig CreateConfig()
    {
        var config = new TypeAdapterConfig();
        config.Scan(typeof(DependencyInjection).Assembly);
        return config;
    }

    [Fact]
    public void CreateFixtureRequest_ShouldMapToCommandWithTypedIds()
    {
        var leagueId = Guid.NewGuid();
        var seasonId = Guid.NewGuid();
        var venueId = Guid.NewGuid();

        var command = new CreateFixtureRequest(Id, leagueId, seasonId, "Home vs Away", StartDate, venueId)
            .Adapt<CreateFixtureCommand>(Config);

        command.SportId.Value.Should().Be(Id);
        command.LeagueId!.Value.Should().Be(leagueId);
        command.SeasonId!.Value.Should().Be(seasonId);
        command.Name.Should().Be("Home vs Away");
        command.StartDate.Should().Be(StartDate);
        command.VenueId!.Value.Should().Be(venueId);
    }

    [Fact]
    public void CreateFixtureRequest_WithSportOnly_ShouldMapOptionalIdsToNull()
    {
        var command = new CreateFixtureRequest(Id, null, null, "Home vs Away", StartDate, null)
            .Adapt<CreateFixtureCommand>(Config);

        command.LeagueId.Should().BeNull();
        command.SeasonId.Should().BeNull();
        command.VenueId.Should().BeNull();
    }

    [Fact]
    public void UpdateFixtureMetadataRequest_ShouldMapToDtoWithTypedVenueId()
    {
        var dto = new UpdateFixtureMetadataRequest("Home vs Away", StartDate, Id).Adapt<UpdateFixtureMetadataDto>(Config);

        dto.Name.Should().Be("Home vs Away");
        dto.StartDate.Should().Be(StartDate);
        dto.VenueId!.Value.Should().Be(Id);
    }

    [Fact]
    public void UpdateFixtureMetadataRequest_WithoutVenue_ShouldMapToNullVenue()
    {
        var dto = new UpdateFixtureMetadataRequest("Home vs Away", StartDate, null).Adapt<UpdateFixtureMetadataDto>(Config);

        dto.VenueId.Should().BeNull();
    }

    [Fact]
    public void UpdateVenueCoordinatesRequest_ShouldMapToDto()
    {
        var dto = new UpdateVenueCoordinatesRequest(52.2, 21.0, "Main St 1", "Warsaw", "Poland")
            .Adapt<UpdateVenueCoordinatesDto>(Config);

        dto.Should().Be(new UpdateVenueCoordinatesDto(52.2, 21.0, "Main St 1", "Warsaw", "Poland"));
    }

    [Fact]
    public void CreateVenueRequest_ShouldMapToCommand()
    {
        var command = new CreateVenueRequest("National Stadium", "Main St 1", "Warsaw", "Poland", 52.2, 21.0)
            .Adapt<CreateVenueCommand>(Config);

        command.Should().Be(new CreateVenueCommand("National Stadium", "Main St 1", "Warsaw", "Poland", 52.2, 21.0));
    }

    [Fact]
    public void UpdateVenueMetadataRequest_ShouldMapToDto()
    {
        new UpdateVenueMetadataRequest("National Stadium").Adapt<UpdateVenueMetadataDto>(Config)
            .Should().Be(new UpdateVenueMetadataDto("National Stadium"));
    }

    [Fact]
    public void RetryVenueGeocoding_ShouldMapRequestToCommandAndResultToResponse()
    {
        var command = new RetryVenueGeocodingRequest([Id]).Adapt<RetryVenueGeocodingCommand>(Config);
        var response = new RetryVenueGeocodingResultDto(3, 2).Adapt<RetryVenueGeocodingResponse>(Config);

        command.VenueIds.Should().ContainSingle().Which.Value.Should().Be(Id);
        response.Should().Be(new RetryVenueGeocodingResponse(3, 2));
    }

    [Fact]
    public void UpdateLeagueAndSportRequests_ShouldMapToDtos()
    {
        new UpdateLeagueMetadataRequest("Ekstraklasa", "Poland").Adapt<UpdateLeagueMetadataDto>(Config)
            .Should().Be(new UpdateLeagueMetadataDto("Ekstraklasa", "Poland"));
        new UpdateSportRequest("Football").Adapt<UpdateSportDto>(Config)
            .Should().Be(new UpdateSportDto("Football"));
    }

    [Fact]
    public void SetCurrentSeasonRequest_ShouldMapToCommandWithTypedId()
    {
        new SetCurrentSeasonRequest(Id).Adapt<SetCurrentSeasonCommand>(Config).SeasonId.Value.Should().Be(Id);
    }
}
