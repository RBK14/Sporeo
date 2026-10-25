using System.Diagnostics;
using System.Net;
using FluentAssertions;
using Sporeo.Gateway.Tests.Infrastructure;

namespace Sporeo.Gateway.Tests.Health;

public sealed class ClusterHealthTests(ClusterHealthTests.FastProbingGatewayFactory factory)
    : IClassFixture<ClusterHealthTests.FastProbingGatewayFactory>
{
    private static readonly TimeSpan HealthChange = TimeSpan.FromSeconds(10);

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task HealthyService_ShouldBeProbedOnItsHealthEndpointAndGetTheTraffic()
    {
        var location = factory.Backend(GatewayApiFactory.LocationApi);

        await Eventually.WaitUntilAsync(
            () => Task.FromResult(location.HealthProbes > 0),
            HealthChange,
            "the gateway probes /health of location-api");
        using var response = await _client.GetAsync("/api/v1/locations/autocomplete");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task UnhealthyService_ShouldGetNoTrafficAndAnswerServiceUnavailableAtOnce_UntilItRecovers()
    {
        // Each test of the class takes down a service of its own, so the fixture is shared safely.
        var fixtures = factory.Backend(GatewayApiFactory.FixturesApi);
        fixtures.Healthy = false;

        try
        {
            await Eventually.WaitUntilAsync(
                async () => await StatusOfAsync("/api/v1/sports") == HttpStatusCode.ServiceUnavailable,
                HealthChange,
                "the gateway takes fixtures-api out of its cluster");

            var path = $"/api/v1/sports/{Guid.NewGuid():N}";
            var stopwatch = Stopwatch.StartNew();
            using var response = await _client.GetAsync(path);
            stopwatch.Stop();

            await response.ShouldBeProblemAsync(HttpStatusCode.ServiceUnavailable);
            stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(1), "nothing is forwarded, so nothing times out");
            factory.ReceivedRequests.Should().NotContain(request => request.Path == path);
        }
        finally
        {
            fixtures.Healthy = true;
        }

        await Eventually.WaitUntilAsync(
            async () => await StatusOfAsync("/api/v1/sports") == HttpStatusCode.OK,
            HealthChange,
            "fixtures-api is back in its cluster");
    }

    [Fact]
    public async Task HealthOfTheGateway_ShouldBeDegradedButAvailableWhileAClusterHasNoDestination()
    {
        var identity = factory.Backend(GatewayApiFactory.IdentityApi);
        identity.Healthy = false;

        try
        {
            await Eventually.WaitUntilAsync(
                async () => await HealthOfTheGatewayAsync() == "Degraded",
                HealthChange,
                "/health of the gateway reports the identity cluster");

            using var response = await _client.GetAsync("/health");
            response.StatusCode.Should().Be(HttpStatusCode.OK, "a service down is no reason to restart the gateway");
        }
        finally
        {
            identity.Healthy = true;
        }

        await Eventually.WaitUntilAsync(
            async () => await HealthOfTheGatewayAsync() == "Healthy",
            HealthChange,
            "/health of the gateway is healthy again");
    }

    [Theory]
    [InlineData("/health")]
    [InlineData("/alive")]
    [InlineData("/health/bus")]
    public async Task HealthEndpoints_ShouldBeAnsweredByTheGatewayWithoutReachingAnyService(string path)
    {
        using var response = await _client.GetAsync(path);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        factory.ReceivedRequests.Should().NotContain(request => request.Path.StartsWith(path));
    }

    private async Task<HttpStatusCode> StatusOfAsync(string path)
    {
        using var response = await _client.GetAsync(path);

        return response.StatusCode;
    }

    private async Task<string> HealthOfTheGatewayAsync()
    {
        using var response = await _client.GetAsync("/health");

        return await response.Content.ReadAsStringAsync();
    }

    /// <summary>
    /// Probes the services every 100 ms, so a service changes its state within a fraction of a second.
    /// </summary>
    public sealed class FastProbingGatewayFactory : GatewayApiFactory
    {
        protected override IReadOnlyDictionary<string, string> Settings =>
            new[] { "identity", "fixtures", "location" }.ToDictionary(
                cluster => $"ReverseProxy:Clusters:{cluster}:HealthCheck:Active:Interval",
                _ => "00:00:00.100");
    }
}
