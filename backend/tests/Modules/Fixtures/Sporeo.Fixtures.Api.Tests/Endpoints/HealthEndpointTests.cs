using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Sporeo.Fixtures.Api.Tests.Endpoints;

public sealed class HealthEndpointTests : IClassFixture<FixturesApiFactory>
{
    private readonly FixturesApiFactory _factory;

    public HealthEndpointTests(FixturesApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Alive_ShouldReturnSuccess()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/alive");

        response.IsSuccessStatusCode.Should().BeTrue();
    }

    [Fact]
    public void BusHealthCheck_ShouldStayOutOfReadiness()
    {
        // The API only delivers its outbox, which keeps the domain events during a broker outage, so the outage
        // must not take the API out of rotation.
        var registrations = _factory.Services.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value.Registrations;

        registrations.Should().Contain(registration => registration.Tags.Contains("masstransit"))
            .And.NotContain(registration => registration.Tags.Contains("masstransit") && registration.Tags.Contains("ready"));
    }
}
