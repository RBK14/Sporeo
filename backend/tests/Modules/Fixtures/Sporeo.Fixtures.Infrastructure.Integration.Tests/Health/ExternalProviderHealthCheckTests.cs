using System.Net;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Sporeo.BuildingBlocks.Infrastructure.Health;

namespace Sporeo.Fixtures.Infrastructure.Integration.Tests.Health;

public sealed class ExternalProviderHealthCheckTests
{
    [Fact]
    public async Task TheSportsDbHealthCheck_ShouldQueryAPublicEndpointWithTheApiKeyAndBeTaggedReady()
    {
        var requestUris = new List<Uri>();
        await using var provider = BuildProvider(request =>
        {
            requestUris.Add(request.RequestUri!);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        var report = await CheckAsync(provider);

        var entry = report.Entries.Should().ContainKey("thesportsdb").WhoseValue;
        entry.Status.Should().Be(HealthStatus.Healthy);
        entry.Tags.Should().Contain("ready");
        // The base URL alone always answers 403, so the check would never be healthy.
        requestUris.Should().ContainSingle()
            .Which.Should().Be(new Uri("https://www.thesportsdb.com/api/v1/json/test-key/all_sports.php"));
    }

    [Fact]
    public async Task TheSportsDbHealthCheck_ShouldBeDegraded_WhenTheProviderRejectsTheKey()
    {
        await using var provider = BuildProvider(_ => new HttpResponseMessage(HttpStatusCode.Forbidden));

        var report = await CheckAsync(provider);

        var entry = report.Entries.Should().ContainKey("thesportsdb").WhoseValue;
        entry.Status.Should().Be(HealthStatus.Degraded);
        entry.Description.Should().Contain("403");
    }

    private static ServiceProvider BuildProvider(Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ExternalProviders:TheSportsDb:BaseUrl"] = "https://www.thesportsdb.com/api/v1/json",
                ["ExternalProviders:TheSportsDb:ApiKey"] = "test-key"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddIntegration(configuration);
        // The primary handler sees the request after the API key handler, as the network would.
        services.AddHttpClient(HttpEndpointHealthCheck.HttpClientName("thesportsdb"))
            .ConfigurePrimaryHttpMessageHandler(() => new StubHandler(respond));

        return services.BuildServiceProvider();
    }

    private static Task<HealthReport> CheckAsync(ServiceProvider provider) =>
        provider.GetRequiredService<HealthCheckService>()
            .CheckHealthAsync(registration => registration.Name == "thesportsdb");

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> factory) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(factory(request));
    }
}
