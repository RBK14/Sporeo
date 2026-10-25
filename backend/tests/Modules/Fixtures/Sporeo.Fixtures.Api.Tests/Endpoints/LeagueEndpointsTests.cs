using System.Net;
using System.Text.Json;
using FluentAssertions;

namespace Sporeo.Fixtures.Api.Tests.Endpoints;

public sealed class LeagueEndpointsTests : IClassFixture<FixturesApiFactory>
{
    private readonly FixturesApiFactory _factory;

    public LeagueEndpointsTests(FixturesApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetActiveLeagues_WithEmptySportId_ShouldReturnValidationProblem()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/v1/leagues?sportId={Guid.Empty}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        body.RootElement.GetProperty("errors").TryGetProperty("sportId", out _).Should().BeTrue();
        body.RootElement.GetProperty("codes").EnumerateArray()
            .Select(code => code.GetString())
            .Should().Contain("League.InvalidSportId");
    }
}
