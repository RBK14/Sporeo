using System.Net;
using System.Text.Json;
using FluentAssertions;
using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;

namespace Sporeo.Fixtures.Api.Tests.Endpoints;

public sealed class LeagueEndpointsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public LeagueEndpointsTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:fixtures-db", "Server=127.0.0.1,1433;Database=fixtures;User ID=sa;Password=placeholder;TrustServerCertificate=true");
            builder.UseSetting("ConnectionStrings:redis", "localhost:6379");
            builder.UseSetting("ExternalProviders:TheSportsDb:BaseUrl", "https://www.thesportsdb.com/api/v1/json/");
            builder.UseSetting("ExternalProviders:TheSportsDb:ApiKey", "test-api-key");
            builder.UseSetting("ExternalProviders:TheSportsDb:RequestsPerMinute", "30");
            builder.UseSetting("ConnectionStrings:rabbitmq", "amqp://guest:guest@localhost:5672");
            builder.UseSetting("ApiDocumentation:Enabled", "false");

            // Replaces the RabbitMQ transport with an in-memory one, so the tests need no broker.
            builder.ConfigureTestServices(services => services.AddMassTransitTestHarness());
        });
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
