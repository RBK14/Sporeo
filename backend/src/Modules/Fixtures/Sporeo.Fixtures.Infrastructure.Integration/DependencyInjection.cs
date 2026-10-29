using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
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
    /// <remarks>
    /// Only the Fixtures worker registers it. TheSportsDB limits requests per IP address regardless of the key, and
    /// the rate limiter below lives in the memory of one process, so a single process owns the whole request budget.
    /// </remarks>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddIntegration(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddTheSportsDb(configuration);
        services.AddExternalProviderHealthChecks();

        return services;
    }

    /// <summary>
    /// Registers the readiness health check for TheSportsDB. It requests a small public endpoint with the configured
    /// key, so it reports both whether TheSportsDB is reachable and whether it accepts the key: the base URL alone
    /// always answers 403.
    /// </summary>
    public static IServiceCollection AddExternalProviderHealthChecks(this IServiceCollection services)
    {
        const string name = "thesportsdb";

        services.AddHealthChecks()
            .AddHttpEndpoint(
                name,
                "TheSportsDB",
                sp => new Uri(
                    $"{sp.GetRequiredService<IOptions<TheSportsDbOptions>>().Value.BaseUrl.TrimEnd('/')}/" +
                    $"{ApiKeyPlacement.DefaultPathPlaceholder}/all_sports.php",
                    UriKind.Absolute),
                tags: ["ready"]);

        // The key replaces the placeholder right before sending, and AddApiKey logs the request before that, so the
        // logs show the placeholder.
        // The check skips the rate limiter of the typed client: its result is cached for a minute, so it sends
        // about one request a minute per process.
        services.AddHttpClient(HttpEndpointHealthCheck.HttpClientName(name))
            .AddTheSportsDbApiKey();

        return services;
    }

    /// <summary>
    /// Adds TheSportsDB HTTP client for fixtures and catalog providers.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddTheSportsDb(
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

                client.BaseAddress = new Uri($"{baseUrl}{ApiKeyPlacement.DefaultPathPlaceholder}/", UriKind.Absolute);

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

        // One smoothed token bucket per client, keyed by the client name, shared by every handler instance.
        services.AddKeyedSingleton<RateLimiter>(theSportsDbClient.Name, (sp, _) =>
        {
            var options = sp.GetRequiredService<IOptions<TheSportsDbOptions>>().Value;
            return new TokenBucketRateLimiter(CreateRateLimiterOptions(options));
        });

        // Strategies run outermost first. The token bucket sits below the retry, so every attempt, including
        // a retry, takes a token and RequestsPerMinute counts every request actually sent to TheSportsDB.
        // It sits above the attempt timeout, so waiting for a token (up to a minute once the bucket is empty)
        // counts only toward the total timeout and never fails an attempt. An open circuit rejects a request
        // before it takes a token. The key is added after the pipeline, right before sending.
        var clientName = theSportsDbClient.Name;
        theSportsDbClient.AddResilienceHandler("thesportsdb", (pipeline, context) =>
        {
            pipeline
                .AddConcurrencyLimiter(new ConcurrencyLimiterOptions
                {
                    PermitLimit = 4,
                    QueueLimit = 10,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                })
                .AddTimeout(TotalRequestTimeout)
                .AddRetry(new HttpRetryStrategyOptions
                {
                    ShouldHandle = CreateTransientHttpPredicate(),
                    MaxRetryAttempts = 3,
                    Delay = TimeSpan.FromSeconds(1),
                    BackoffType = DelayBackoffType.Exponential,
                    UseJitter = true,
                    ShouldRetryAfterHeader = true
                })
                .AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
                {
                    ShouldHandle = CreateCircuitBreakerPredicate(),
                    FailureRatio = 0.5,
                    SamplingDuration = TimeSpan.FromSeconds(30),
                    MinimumThroughput = 10,
                    BreakDuration = TimeSpan.FromSeconds(30)
                })
                .AddRateLimiter(context.ServiceProvider.GetRequiredKeyedService<RateLimiter>(clientName))
                .AddTimeout(AttemptTimeout);
        });

        theSportsDbClient.AddTheSportsDbApiKey();

        // Typed HttpClient is TheSportsDbApi; the facade resolves through it so BaseAddress
        // and the API key handler are applied.
        services.AddTransient<TheSportsDbClient>();
        services.AddTransient<IExternalProviderClient>(sp => sp.GetRequiredService<TheSportsDbClient>());
        services.AddTransient<IExternalProviderCatalogClient>(sp => sp.GetRequiredService<TheSportsDbClient>());
        services.AddTransient<IExternalProviderClientRegistry, ExternalProviderClientRegistry>();
        services.AddScoped<IExternalProviderGateway, ExternalProviderGateway>();

        return services;
    }

    /// <summary>
    /// Builds the smoothed token-bucket options: one token every <c>60 s / RequestsPerMinute</c>, capacity 1.
    /// Tests may copy these options, set <see cref="TokenBucketRateLimiterOptions.AutoReplenishment"/> to
    /// <see langword="false"/>, and call <see cref="TokenBucketRateLimiter.TryReplenish"/>.
    /// </summary>
    internal static TokenBucketRateLimiterOptions CreateRateLimiterOptions(TheSportsDbOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentOutOfRangeException.ThrowIfLessThan(options.RequestsPerMinute, 1);

        return new TokenBucketRateLimiterOptions
        {
            TokenLimit = 1,
            TokensPerPeriod = 1,
            ReplenishmentPeriod = TimeSpan.FromMinutes(1) / options.RequestsPerMinute,
            QueueLimit = 1000,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst
        };
    }

    // TheSportsDB takes the key as a path segment, in place of the placeholder in the URL of every request.
    private static IHttpClientBuilder AddTheSportsDbApiKey(this IHttpClientBuilder client) =>
        client.AddApiKey<TheSportsDbOptions>(
            options => options.ApiKey,
            ApiKeyPlacement.PathPlaceholder(),
            "TheSportsDB");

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
