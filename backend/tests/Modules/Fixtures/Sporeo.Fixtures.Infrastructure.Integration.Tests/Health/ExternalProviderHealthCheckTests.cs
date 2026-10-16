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
    public async Task TheSportsDbHealthCheck_ShouldQueryBaseUrlAndBeTaggedReady()
    {
        var requestUris = new List<Uri>();
        var handler = new StubHandler(request =>
        {
            requestUris.Add(request.RequestUri!);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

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
        services.AddHttpClient(HttpEndpointHealthCheck.HttpClientName("thesportsdb"))
            .ConfigurePrimaryHttpMessageHandler(() => handler);
        await using var provider = services.BuildServiceProvider();

        var report = await provider.GetRequiredService<HealthCheckService>()
            .CheckHealthAsync(registration => registration.Name == "thesportsdb");

        var entry = report.Entries.Should().ContainKey("thesportsdb").WhoseValue;
        entry.Status.Should().Be(HealthStatus.Healthy);
        entry.Tags.Should().Contain("ready");
        requestUris.Should().ContainSingle()
            .Which.Should().Be(new Uri("https://www.thesportsdb.com/api/v1/json/"));
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> factory) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(factory(request));
    }
}
