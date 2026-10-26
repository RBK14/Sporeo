using System.Collections.Concurrent;
using System.Net;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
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

    [Fact]
    public async Task TheSportsDbHealthCheck_ShouldNotLogTheApiKey()
    {
        var logs = new CapturingLoggerProvider();
        await using var provider = BuildProvider(_ => new HttpResponseMessage(HttpStatusCode.OK), logs);

        await CheckAsync(provider);

        // The key sits in the path, which the logs of HttpClient do not redact.
        logs.Messages.Should().NotBeEmpty()
            .And.NotContain(message => message.Contains("test-key", StringComparison.Ordinal));
    }

    private static ServiceProvider BuildProvider(
        Func<HttpRequestMessage, HttpResponseMessage> respond,
        ILoggerProvider? logs = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ExternalProviders:TheSportsDb:BaseUrl"] = "https://www.thesportsdb.com/api/v1/json",
                ["ExternalProviders:TheSportsDb:ApiKey"] = "test-key"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging(logging =>
        {
            if (logs is not null)
            {
                // With a rule of the provider itself, which overrides every rule without a provider.
                logging.SetMinimumLevel(LogLevel.Trace)
                    .AddProvider(logs)
                    .AddFilter<CapturingLoggerProvider>(null, LogLevel.Trace);
            }
        });
        services.AddIntegration(configuration);
        // The primary handler sees the request after the API key handler, as the network would.
        services.AddHttpClient(HttpEndpointHealthCheck.HttpClientName("thesportsdb"))
            .ConfigurePrimaryHttpMessageHandler(() => new StubHandler(respond));

        return services.BuildServiceProvider();
    }

    private static Task<HealthReport> CheckAsync(ServiceProvider provider) =>
        provider.GetRequiredService<HealthCheckService>()
            .CheckHealthAsync(registration => registration.Name == "thesportsdb");

    private sealed class CapturingLoggerProvider : ILoggerProvider
    {
        private readonly ConcurrentQueue<string> _messages = new();

        public IReadOnlyList<string> Messages => _messages.ToArray();

        public ILogger CreateLogger(string categoryName) => new CapturingLogger(_messages);

        public void Dispose()
        {
        }

        private sealed class CapturingLogger(ConcurrentQueue<string> messages) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter) =>
                messages.Enqueue($"{formatter(state, exception)} {exception}");
        }
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> factory) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(factory(request));
    }
}
