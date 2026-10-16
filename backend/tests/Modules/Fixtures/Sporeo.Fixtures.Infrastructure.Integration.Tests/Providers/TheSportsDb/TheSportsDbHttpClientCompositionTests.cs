using System.Net;
using System.Text;
using System.Threading.RateLimiting;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.Fixtures.Infrastructure.Integration.Providers.TheSportsDb;

namespace Sporeo.Fixtures.Infrastructure.Integration.Tests.Providers.TheSportsDb;

public sealed class TheSportsDbHttpClientCompositionTests
{
    private const int RequestsPerMinute = 10;

    [Fact]
    public async Task TheSportsDbApi_ShouldSendKeyInPathAndTakeATokenForEveryAttemptIncludingRetries()
    {
        var requestUris = new List<Uri>();
        var responses = new Queue<HttpStatusCode>([HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK]);
        var handler = new StubHandler(request =>
        {
            requestUris.Add(request.RequestUri!);
            return new HttpResponseMessage(responses.Dequeue())
            {
                Content = new StringContent("""{"events":[]}""", Encoding.UTF8, "application/json")
            };
        });

        var services = CreateServices();
        services.AddHttpClient<TheSportsDbApi>().ConfigurePrimaryHttpMessageHandler(() => handler);
        await using var provider = services.BuildServiceProvider();

        var result = await provider.GetRequiredService<TheSportsDbApi>()
            .FetchAsync<TheSportsDbEventsResponse>("eventspastleague.php?id=4328", CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        requestUris.Should().HaveCount(2);
        requestUris.Should().OnlyContain(uri =>
            uri.AbsolutePath == "/api/v1/json/test-key/eventspastleague.php");

        var rateLimiter = provider.GetRequiredKeyedService<RateLimiter>(nameof(TheSportsDbApi));
        rateLimiter.GetStatistics()!.CurrentAvailablePermits.Should().Be(RequestsPerMinute - 2);
    }

    [Fact]
    public async Task TheSportsDbApi_WhenWaitingForATokenLongerThanTheAttemptTimeout_ShouldStillSendTheRequest()
    {
        var callCount = 0;
        var handler = new StubHandler(_ =>
        {
            Interlocked.Increment(ref callCount);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"events":[]}""", Encoding.UTF8, "application/json")
            };
        });

        // One permit held by the test stands in for an empty token bucket.
        using var rateLimiter = new ConcurrencyLimiter(new ConcurrencyLimiterOptions { PermitLimit = 1, QueueLimit = 1 });
        var heldPermit = await rateLimiter.AcquireAsync();

        var services = CreateServices();
        services.AddKeyedSingleton<RateLimiter>(nameof(TheSportsDbApi), rateLimiter);
        services.AddHttpClient<TheSportsDbApi>().ConfigurePrimaryHttpMessageHandler(() => handler);
        await using var provider = services.BuildServiceProvider();

        var fetch = provider.GetRequiredService<TheSportsDbApi>()
            .FetchAsync<TheSportsDbEventsResponse>("eventspastleague.php?id=4328", CancellationToken.None);

        // Longer than the 5 second attempt timeout, shorter than the 90 second total timeout.
        await Task.Delay(TimeSpan.FromSeconds(6));
        callCount.Should().Be(0, "the request is still waiting for a token");
        heldPermit.Dispose();

        var result = await fetch.WaitAsync(TimeSpan.FromSeconds(10));

        result.IsSuccess.Should().BeTrue();
        callCount.Should().Be(1);
    }

    private static IServiceCollection CreateServices()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ExternalProviders:TheSportsDb:BaseUrl"] = "https://www.thesportsdb.com/api/v1/json/",
                ["ExternalProviders:TheSportsDb:ApiKey"] = "test-key",
                ["ExternalProviders:TheSportsDb:RequestsPerMinute"] = RequestsPerMinute.ToString()
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddTheSportsDb(configuration);

        return services;
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> factory) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(factory(request));
    }
}
