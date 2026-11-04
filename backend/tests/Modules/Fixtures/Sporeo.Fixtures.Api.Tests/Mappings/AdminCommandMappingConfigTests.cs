using FluentAssertions;
using Mapster;
using Sporeo.Fixtures.Application.Venues.Commands.CreateVenue;
using Sporeo.Fixtures.Application.Venues.Commands.RetryVenueGeocoding;
using Sporeo.Fixtures.Contracts.Venues.Requests;
using Sporeo.Fixtures.Contracts.Venues.Responses;

namespace Sporeo.Fixtures.Api.Tests.Mappings;

public class AdminCommandMappingConfigTests
{
    private static readonly TypeAdapterConfig Config = CreateConfig();
    private static readonly Guid Id = Guid.Parse("55555555-5555-5555-5555-555555555555");

    private static TypeAdapterConfig CreateConfig()
    {
        var config = new TypeAdapterConfig();
        config.Scan(typeof(DependencyInjection).Assembly);
        return config;
    }

    [Fact]
    public void CreateVenueRequest_ShouldMapToCommand()
    {
        var command = new CreateVenueRequest("National Stadium", "Main St 1", "Warsaw", "Poland", 52.2, 21.0)
            .Adapt<CreateVenueCommand>(Config);

        command.Should().Be(new CreateVenueCommand("National Stadium", "Main St 1", "Warsaw", "Poland", 52.2, 21.0));
    }

    [Fact]
    public void RetryVenueGeocoding_ShouldMapRequestToCommandAndResultToResponse()
    {
        var command = new RetryVenueGeocodingRequest([Id]).Adapt<RetryVenueGeocodingCommand>(Config);
        var response = new RetryVenueGeocodingResultDto(3, 2).Adapt<RetryVenueGeocodingResponse>(Config);

        command.VenueIds.Should().ContainSingle().Which.Value.Should().Be(Id);
        response.Should().Be(new RetryVenueGeocodingResponse(3, 2));
    }
}
