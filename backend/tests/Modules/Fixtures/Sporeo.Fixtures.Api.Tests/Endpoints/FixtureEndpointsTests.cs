using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Sporeo.Fixtures.Api.Tests.Endpoints;

public sealed class FixtureEndpointsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public FixtureEndpointsTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:fixtures-db", "Server=127.0.0.1,1433;Database=fixtures;User ID=sa;Password=placeholder;TrustServerCertificate=true");
            builder.UseSetting("ConnectionStrings:redis", "localhost:6379");
            builder.UseSetting("ConnectionStrings:rabbitmq", "amqp://guest:guest@localhost:5672");
            builder.UseSetting("ExternalProviders:TheSportsDb:BaseUrl", "https://www.thesportsdb.com/api/v1/json/");
            builder.UseSetting("ExternalProviders:TheSportsDb:ApiKey", "test-api-key");
            builder.UseSetting("ExternalProviders:TheSportsDb:RequestsPerMinute", "30");
            builder.UseSetting("ApiDocumentation:Enabled", "false");
        });
    }

    // Minimal APIs only throw on binding failures in Development by default – Production must answer the same way.
    [Theory]
    [InlineData("/api/v1/fixtures/nearby?latitude=51.5&longitude=-0.12", "RadiusInMeters", "Development")]
    [InlineData("/api/v1/fixtures/nearby?latitude=51.5&longitude=-0.12", "RadiusInMeters", "Production")]
    [InlineData("/api/v1/fixtures/nearby?latitude=abc&longitude=-0.12&radiusInMeters=1000", "Latitude", "Development")]
    [InlineData("/api/v1/fixtures/nearby?latitude=abc&longitude=-0.12&radiusInMeters=1000", "Latitude", "Production")]
    public async Task GetNearbyFixtures_WithUnboundParameter_ShouldReturnBadRequestProblem(
        string url,
        string parameter,
        string environment)
    {
        var client = _factory.WithWebHostBuilder(builder => builder.UseEnvironment(environment)).CreateClient();

        var response = await client.GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (response.Content.Headers.ContentType?.MediaType).Should().Be("application/problem+json");

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        body.RootElement.GetProperty("status").GetInt32().Should().Be((int)HttpStatusCode.BadRequest);
        body.RootElement.GetProperty("title").GetString().Should().Be("The request is invalid.");
        body.RootElement.GetProperty("detail").GetString().Should().Contain(parameter);
    }
}
