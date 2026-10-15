using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Timeout;
using Sporeo.BuildingBlocks.Infrastructure.Health;
using Sporeo.BuildingBlocks.Infrastructure.Http;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Infrastructure.Integration.Configuration;
using Sporeo.Fixtures.Infrastructure.Integration.Providers;
using Sporeo.Fixtures.Infrastructure.Integration.Providers.TheSportsDb;
using System.Net;
using System.Net.Http.Headers;
using System.Threading.RateLimiting;
using Sporeo.Fixtures.Application.Catalogs.Abstractions;

namespace Sporeo.Fixtures.Infrastructure.Integration;

/// <summary>
/// Registers external integration services for fixture providers.
/// </summary>
public static class DependencyInjection
{
    private static readonly TimeSpan TotalRequestTimeout = TimeSpan.FromSeconds(90);
    private static readonly TimeSpan AttemptTimeout = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Adds typed HTTP clients, options and readiness health checks for TheSportsDB.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddIntegration(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddExternalFixtures(configuration);
        services.AddExternalProviderHealthChecks();

        return services;
    }

    /// <summary>
    /// Registers the readiness health check for the upstream TheSportsDB endpoint.
    /// </summary>
    public static IServiceCollection AddExternalProviderHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddHttpEndpoint(
                "thesportsdb",
                "TheSportsDB",
                sp => new Uri(
                    sp.GetRequiredService<IOptions<TheSportsDbOptions>>().Value.BaseUrl.TrimEnd('/') + "/",
                    UriKind.Absolute),
                tags: ["ready"]);

        return services;
    }

    /// <summary>
    /// Adds TheSportsDB HTTP client for fixtures and catalog providers.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddExternalFixtures(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<TheSportsDbOptions>()
            .Bind(configuration.GetSection(TheSportsDbOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var uri) &&
                           uri.Scheme == Uri.UriSchemeHttps &&
                           !string.IsNullOrWhiteSpace(options.ApiKey),
                "ExternalProviders:TheSportsDb requires an HTTPS BaseUrl and ApiKey.")
            .ValidateOnStart();

        services.AddSingleton<TheSportsDbFixtureMapper>();

        var theSportsDbClient = services.AddHttpClient<TheSportsDbApi>((sp, client) =>
            {
                var options = sp.GetRequiredService<IOptions<TheSportsDbOptions>>().Value;
                var baseUrl = options.BaseUrl.TrimEnd('/') + "/";

                client.BaseAddress = new Uri($"{baseUrl}[API_KEY]/", UriKind.Absolute);

                // Polly owns both timeout scopes; HttpClient.Timeout must not compete with them.
                client.Timeout = Timeout.InfiniteTimeSpan;
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                ConnectTimeout = TimeSpan.FromSeconds(5),
                MaxConnectionsPerServer = 4,
                AutomaticDecompression = DecompressionMethods.All
            });

        // Handlers run in registration order. Resilience comes first, so each retry attempt below it
        // also takes a token and RequestsPerMinute counts every request actually sent to TheSportsDB.
        // The key is added last, right before sending.
        theSportsDbClient.AddStandardResilienceHandler(options =>
            {
                options.RateLimiter.DefaultRateLimiterOptions = new ConcurrencyLimiterOptions
                {
                    PermitLimit = 4,
                    QueueLimit = 10,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                };

                options.TotalRequestTimeout.Timeout = TotalRequestTimeout;

                options.Retry.ShouldHandle = CreateTransientHttpPredicate();
                options.Retry.MaxRetryAttempts = 3;
                options.Retry.Delay = TimeSpan.FromSeconds(1);
                options.Retry.BackoffType = DelayBackoffType.Exponential;
                options.Retry.UseJitter = true;
                options.Retry.ShouldRetryAfterHeader = true;

                options.CircuitBreaker.ShouldHandle = CreateCircuitBreakerPredicate();
                options.CircuitBreaker.FailureRatio = 0.5;
                options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
                options.CircuitBreaker.MinimumThroughput = 10;
                options.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(30);

                options.AttemptTimeout.Timeout = AttemptTimeout;
            });

        theSportsDbClient
            .AddRateLimiting(sp =>
            {
                var options = sp.GetRequiredService<IOptions<TheSportsDbOptions>>().Value;

                return new TokenBucketRateLimiter(new TokenBucketRateLimiterOptions
                {
                    TokenLimit = options.RequestsPerMinute,
                    TokensPerPeriod = options.RequestsPerMinute,
                    ReplenishmentPeriod = TimeSpan.FromMinutes(1),
                    QueueLimit = 1000,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                });
            })
            .AddApiKey<TheSportsDbOptions>(
                options => options.ApiKey,
                ApiKeyPlacement.PathPlaceholder(),
                "TheSportsDB");

        // Typed HttpClient is TheSportsDbApi; the facade resolves through it so BaseAddress
        // and the API key handler are applied.
        services.AddTransient<TheSportsDbClient>();
        services.AddTransient<IExternalProviderClient>(sp => sp.GetRequiredService<TheSportsDbClient>());
        services.AddTransient<IExternalProviderCatalogClient>(sp => sp.GetRequiredService<TheSportsDbClient>());
        services.AddTransient<IExternalProviderClientRegistry, ExternalProviderClientRegistry>();
        services.AddScoped<IExternalProviderGateway, ExternalProviderGateway>();

        return services;
    }

    private static PredicateBuilder<HttpResponseMessage> CreateTransientHttpPredicate() =>
        new PredicateBuilder<HttpResponseMessage>()
            .Handle<HttpRequestException>()
            .HandleResult(static response => response.StatusCode is
                HttpStatusCode.InternalServerError or
                HttpStatusCode.BadGateway or
                HttpStatusCode.ServiceUnavailable or
                HttpStatusCode.GatewayTimeout or
                HttpStatusCode.TooManyRequests);

    private static PredicateBuilder<HttpResponseMessage> CreateCircuitBreakerPredicate() =>
        CreateTransientHttpPredicate()
            .Handle<TimeoutRejectedException>();
}
