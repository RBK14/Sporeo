using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Timeout;
using Sporeo.BuildingBlocks.Infrastructure;
using Sporeo.BuildingBlocks.Infrastructure.Health;
using Sporeo.BuildingBlocks.Infrastructure.Http;
using Sporeo.BuildingBlocks.Infrastructure.Messaging;
using Sporeo.Location.Core.Geocoding.Abstractions;
using Sporeo.Location.Core.Search.Abstractions;
using Sporeo.Location.Infrastructure.Caching;
using Sporeo.Location.Infrastructure.Configuration;
using Sporeo.Location.Infrastructure.Http;
using Sporeo.Location.Infrastructure.Messaging;
using Sporeo.Location.Infrastructure.Persistence;
using Sporeo.Location.Infrastructure.Providers;
using Sporeo.Location.Infrastructure.Providers.Google;
using Sporeo.Location.Infrastructure.Providers.GooglePlaces;
using Sporeo.Location.Infrastructure.Providers.Nominatim;
using System.Net;
using System.Net.Http.Headers;
using System.Threading.RateLimiting;

namespace Sporeo.Location.Infrastructure;

/// <summary>
/// Registers Location infrastructure services: the geocoding providers with their fallback decorator, the health check,
/// location search backed by Google Places,
/// the Location database and the event bus.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// The prefix of the Location queues named after consumers.
    /// </summary>
    public const string EventBusEndpointPrefix = "location";

    private static readonly TimeSpan GoogleTotalRequestTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan GoogleAttemptTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan PlacesTotalRequestTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan PlacesAttemptTimeout = TimeSpan.FromSeconds(2);

    private static readonly string[] PlaceholderUserAgents =
    [
        "contact@example.com",
        "example.com"
    ];

    /// <summary>
    /// Adds geocoding with the Nominatim primary and Google fallback providers, the readiness health check
    /// and location search backed by Google Places.
    /// Requires <c>AddBuildingBlocksCaching</c> so <see cref="IGeocodingService"/> can resolve <c>ICacheService</c>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddGeocoding(configuration);
        services.AddGeocodingHealthChecks();
        services.AddPlacesSearch(configuration);

        return services;
    }

    /// <summary>
    /// Adds the Location database, which holds the MassTransit inbox and outbox.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration containing the <c>location-db</c> connection string.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the <c>location-db</c> connection string is missing or blank.</exception>
    public static IServiceCollection AddDatabase(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("location-db");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Connection string 'location-db' was not found.");
        }

        services.AddDbContext<LocationDbContext>(options => options.ConfigureDatabase(connectionString));

        return services;
    }

    /// <summary>
    /// Adds the event bus with the geocoding consumer behind the Entity Framework inbox and outbox.
    /// Requires <see cref="AddGeocoding"/> so the consumer can resolve <see cref="IGeocodingService"/>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">
    /// The application configuration containing the <c>location-db</c> and <c>rabbitmq</c> connection strings.
    /// </param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddEventBus(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDatabase(configuration);

        services.AddBuildingBlocksEventBus(configuration, EventBusEndpointPrefix, bus => ConfigureBus(bus, configuration));

        return services;
    }

    /// <summary>
    /// Registers the standard Entity Framework inbox and outbox of <see cref="LocationDbContext"/> and the geocoding
    /// consumer on the bus. The only composition of the Location bus: the host and the endpoint tests both use it.
    /// It composes the standard through <c>AddEventBusOutbox</c> rather than <c>AddBuildingBlocksEventBus&lt;TDbContext&gt;</c>,
    /// which adds nothing beyond it, so the tests on the test harness get exactly what the host runs.
    /// </summary>
    /// <param name="bus">The bus registration to configure.</param>
    /// <param name="configuration">The application configuration containing the <c>EventBus</c> section.</param>
    internal static void ConfigureBus(IBusRegistrationConfigurator bus, IConfiguration configuration)
    {
        bus.AddEventBusOutbox<LocationDbContext>(OutboxDatabase.Postgres, configuration);
        bus.AddConsumer<GeocodeVenueConsumer, GeocodeVenueConsumerDefinition>();
    }

    /// <summary>
    /// Applies pending EF Core migrations for the Location database.
    /// </summary>
    /// <param name="serviceProvider">The root service provider.</param>
    /// <returns>A task that completes when migrations have been applied.</returns>
    public static async Task InitializeDatabaseAsync(this IServiceProvider serviceProvider)
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LocationDbContext>();

        // On an empty PostgreSQL database EF Core reads the migrations history before it creates the table, and logs
        // the failed read as an error although it recovers. Creating the database and the table first keeps that log
        // clean; the migrations themselves still run under the EF Core migration lock.
        var databaseCreator = dbContext.GetService<IRelationalDatabaseCreator>();
        if (!await databaseCreator.ExistsAsync())
            await databaseCreator.CreateAsync();

        await dbContext.GetService<IHistoryRepository>().CreateIfNotExistsAsync();
        await dbContext.Database.MigrateAsync();
    }

    /// <summary>
    /// Registers the readiness health check for the upstream Nominatim status endpoint.
    /// It sends the same identifying User-Agent as the geocoding client, as the Nominatim usage policy requires.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddGeocodingHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddHttpEndpoint(
                "nominatim",
                "Nominatim",
                sp => new Uri(GetNominatimOptions(sp).BaseUrl.TrimEnd('/') + "/status.php", UriKind.Absolute),
                (sp, client) => client.DefaultRequestHeaders.UserAgent.ParseAdd(GetNominatimOptions(sp).UserAgent),
                tags: ["ready"]);

        return services;
    }

    private static NominatimOptions GetNominatimOptions(IServiceProvider serviceProvider) =>
        serviceProvider.GetRequiredService<IOptions<NominatimOptions>>().Value;

    /// <summary>
    /// Adds geocoding: Nominatim as the primary provider, Google as the fallback provider,
    /// the shared result cache and <see cref="IGeocodingService"/> as the fallback decorator over both.
    /// Requires <c>AddBuildingBlocksCaching</c> so the cache can resolve <c>ICacheService</c>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddGeocoding(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);

        services.AddOptions<GeocodingCacheOptions>()
            .Bind(configuration.GetSection(GeocodingCacheOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => options.FoundCacheTtl > TimeSpan.Zero && options.MissCacheTtl > TimeSpan.Zero,
                "Geocoding:Cache TTLs must be greater than zero.")
            .ValidateOnStart();

        services.AddSingleton<GeocodingCache>();

        services.AddNominatimGeocoding(configuration);
        services.AddGoogleGeocoding(configuration);

        services.AddTransient<IGeocodingService, FallbackGeocodingDecorator>();

        return services;
    }

    private static void AddNominatimGeocoding(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<NominatimOptions>()
            .Bind(configuration.GetSection(NominatimOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var uri) &&
                           uri.Scheme == Uri.UriSchemeHttps,
                "Geocoding:Nominatim requires an absolute HTTPS BaseUrl.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.UserAgent) &&
                           !PlaceholderUserAgents.Any(placeholder =>
                               options.UserAgent.Contains(placeholder, StringComparison.OrdinalIgnoreCase)),
                "Geocoding:Nominatim requires a non-placeholder identifying User-Agent.")
            .Validate(
                options => options.MinRequestInterval >= TimeSpan.FromSeconds(1),
                "Geocoding:Nominatim MinRequestInterval must be at least 1 second.")
            .Validate(
                options => options.RateLimitMaxDelay >= options.MinRequestInterval,
                "Geocoding:Nominatim RateLimitMaxDelay must not be shorter than MinRequestInterval.")
            .Validate(
                options => options.RequestTimeout > TimeSpan.Zero,
                "Geocoding:Nominatim RequestTimeout must be greater than zero.")
            .ValidateOnStart();

        var nominatimClient = services.AddHttpClient<NominatimGeocodingService>((sp, client) =>
            {
                var options = sp.GetRequiredService<IOptions<NominatimOptions>>().Value;
                client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/", UriKind.Absolute);

                // Polly owns the per-attempt timeout; HttpClient.Timeout must not cut the 429 retries short.
                client.Timeout = Timeout.InfiniteTimeSpan;
                client.DefaultRequestHeaders.UserAgent.ParseAdd(options.UserAgent);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                ConnectTimeout = TimeSpan.FromSeconds(5),
                MaxConnectionsPerServer = 1,
                AutomaticDecompression = DecompressionMethods.All
            });

        // Handlers run in registration order. The resilience handler comes first, so every attempt below it,
        // including a 429 retry, waits for its own permit: one request at a time, MinRequestInterval apart.
        // No standard resilience retries: only 429 is retried, every other failure goes straight to the Google fallback.
        nominatimClient.AddResilienceHandler("nominatim-rate-limit", (pipeline, context) =>
            {
                var options = context.ServiceProvider.GetRequiredService<IOptions<NominatimOptions>>().Value;
                var timeProvider = context.ServiceProvider.GetRequiredService<TimeProvider>();

                if (options.RateLimitRetryCount > 0)
                {
                    pipeline.AddRetry(new HttpRetryStrategyOptions
                    {
                        ShouldHandle = static args => ValueTask.FromResult(
                            args.Outcome.Result?.StatusCode == HttpStatusCode.TooManyRequests),
                        MaxRetryAttempts = options.RateLimitRetryCount,
                        Delay = options.MinRequestInterval,
                        MaxDelay = options.RateLimitMaxDelay,
                        BackoffType = DelayBackoffType.Exponential,
                        UseJitter = true,
                        ShouldRetryAfterHeader = false,
                        DelayGenerator = args => ValueTask.FromResult(
                            GetRetryAfterDelay(args.Outcome.Result, options.RateLimitMaxDelay, timeProvider))
                    });
                }

                pipeline.AddTimeout(options.RequestTimeout);
            });

        nominatimClient.AddOutgoingRateLimit(sp =>
        {
            var options = sp.GetRequiredService<IOptions<NominatimOptions>>().Value;

            return new SequentialIntervalRateLimiter(
                new SequentialIntervalRateLimiterOptions
                {
                    MinInterval = options.MinRequestInterval,
                    QueueLimit = options.RateLimitQueueLimit
                },
                sp.GetRequiredService<TimeProvider>());
        });
    }

    private static void AddGoogleGeocoding(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<GoogleGeocodingOptions>()
            .Bind(configuration.GetSection(GoogleGeocodingOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var uri) &&
                           uri.Scheme == Uri.UriSchemeHttps &&
                           !string.IsNullOrWhiteSpace(options.ApiKey),
                "Geocoding:Google requires an HTTPS BaseUrl and ApiKey.")
            .ValidateOnStart();

        var googleClient = services.AddHttpClient<GoogleGeocodingService>((sp, client) =>
            {
                var options = sp.GetRequiredService<IOptions<GoogleGeocodingOptions>>().Value;
                client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/", UriKind.Absolute);

                // Polly owns both timeout scopes; HttpClient.Timeout must not compete with them.
                client.Timeout = Timeout.InfiniteTimeSpan;
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                ConnectTimeout = TimeSpan.FromSeconds(5),
                AutomaticDecompression = DecompressionMethods.All
            });

        // Handlers run in registration order. Resilience comes first, so each retry attempt
        // also waits for a rate limiter permit, and the key is added last, right before sending.
        googleClient.AddStandardResilienceHandler(options =>
        {
            options.TotalRequestTimeout.Timeout = GoogleTotalRequestTimeout;

            // 429 is left out: a local or Google rate limit is returned as Geocoding.RateLimited
            // and the message is redelivered later.
            options.Retry.ShouldHandle = CreateGoogleTransientPredicate();
            options.Retry.MaxRetryAttempts = 2;
            options.Retry.Delay = TimeSpan.FromSeconds(1);
            options.Retry.BackoffType = DelayBackoffType.Exponential;
            options.Retry.UseJitter = true;

            options.CircuitBreaker.ShouldHandle = CreateGoogleTransientPredicate();
            options.CircuitBreaker.FailureRatio = 0.5;
            options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
            options.CircuitBreaker.MinimumThroughput = 10;
            options.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(30);

            options.AttemptTimeout.Timeout = GoogleAttemptTimeout;
        });

        googleClient
            .AddOutgoingRateLimit(sp =>
            {
                var options = sp.GetRequiredService<IOptions<GoogleGeocodingOptions>>().Value;

                return new TokenBucketRateLimiter(new TokenBucketRateLimiterOptions
                {
                    TokenLimit = options.RequestsPerSecond,
                    TokensPerPeriod = options.RequestsPerSecond,
                    ReplenishmentPeriod = TimeSpan.FromSeconds(1),
                    QueueLimit = options.RateLimitQueueLimit,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                });
            })
            .AddApiKey<GoogleGeocodingOptions>(
                options => options.ApiKey,
                ApiKeyPlacement.QueryParameter("key"),
                "Google Geocoding");
    }

    /// <summary>
    /// Adds <see cref="ISearchService"/> backed by the Google Places API (New).
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddPlacesSearch(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<GooglePlacesOptions>()
            .Bind(configuration.GetSection(GooglePlacesOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var uri) &&
                           uri.Scheme == Uri.UriSchemeHttps &&
                           !string.IsNullOrWhiteSpace(options.ApiKey),
                "Search:Google requires an HTTPS BaseUrl and ApiKey.")
            .ValidateOnStart();

        var placesClient = services.AddHttpClient<ISearchService, GooglePlacesSearchService>((sp, client) =>
            {
                var options = sp.GetRequiredService<IOptions<GooglePlacesOptions>>().Value;
                client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/", UriKind.Absolute);

                // Polly owns both timeout scopes; HttpClient.Timeout must not compete with them.
                client.Timeout = Timeout.InfiniteTimeSpan;
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                ConnectTimeout = TimeSpan.FromSeconds(5),
                AutomaticDecompression = DecompressionMethods.All
            });

        // A user is waiting for the suggestions, so a slow answer is worth less than a quick failure:
        // short timeouts and a single quick retry.
        placesClient.AddStandardResilienceHandler(options =>
        {
            options.TotalRequestTimeout.Timeout = PlacesTotalRequestTimeout;

            // 429 is left out: retrying a rate limit right away only makes it worse.
            options.Retry.ShouldHandle = CreateGoogleTransientPredicate();
            options.Retry.MaxRetryAttempts = 1;
            options.Retry.Delay = TimeSpan.FromMilliseconds(200);
            options.Retry.BackoffType = DelayBackoffType.Constant;
            options.Retry.UseJitter = true;

            options.CircuitBreaker.ShouldHandle = CreateGoogleTransientPredicate();
            options.CircuitBreaker.FailureRatio = 0.5;
            options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
            options.CircuitBreaker.MinimumThroughput = 10;
            options.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(30);

            options.AttemptTimeout.Timeout = PlacesAttemptTimeout;
        });

        placesClient
            .AddOutgoingRateLimit(sp =>
            {
                var options = sp.GetRequiredService<IOptions<GooglePlacesOptions>>().Value;

                return new TokenBucketRateLimiter(new TokenBucketRateLimiterOptions
                {
                    TokenLimit = options.RequestsPerSecond,
                    TokensPerPeriod = options.RequestsPerSecond,
                    ReplenishmentPeriod = TimeSpan.FromSeconds(1),
                    QueueLimit = options.RateLimitQueueLimit,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                });
            })
            .AddApiKey<GooglePlacesOptions>(
                options => options.ApiKey,
                ApiKeyPlacement.Header("X-Goog-Api-Key"),
                "Google Places");

        return services;
    }

    private static TimeSpan? GetRetryAfterDelay(
        HttpResponseMessage? response,
        TimeSpan maxDelay,
        TimeProvider timeProvider)
    {
        var retryAfter = response?.Headers.RetryAfter;
        var delay = retryAfter?.Delta ?? retryAfter?.Date - timeProvider.GetUtcNow();

        // Null falls back to the exponential backoff of the retry strategy.
        if (delay is not { } value || value <= TimeSpan.Zero)
            return null;

        return value < maxDelay ? value : maxDelay;
    }

    private static PredicateBuilder<HttpResponseMessage> CreateGoogleTransientPredicate() =>
        new PredicateBuilder<HttpResponseMessage>()
            .Handle<HttpRequestException>()
            .Handle<TimeoutRejectedException>()
            .HandleResult(static response => response.StatusCode is
                HttpStatusCode.InternalServerError or
                HttpStatusCode.BadGateway or
                HttpStatusCode.ServiceUnavailable or
                HttpStatusCode.GatewayTimeout);
}
