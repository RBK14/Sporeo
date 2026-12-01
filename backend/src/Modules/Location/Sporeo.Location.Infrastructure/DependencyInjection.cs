// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit;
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
using Sporeo.BuildingBlocks.Infrastructure.Persistence.Postgres;
using Sporeo.Location.Core.Geocoding.Abstractions;
using Sporeo.Location.Core.Search.Abstractions;
using Sporeo.Location.Infrastructure.Caching;
using Sporeo.Location.Infrastructure.Configuration;
using Sporeo.Location.Infrastructure.Http;
using Sporeo.Location.Infrastructure.Messaging;
using Sporeo.Location.Infrastructure.Persistence;
using Sporeo.Location.Infrastructure.Providers;
using Sporeo.Location.Infrastructure.Providers.GooglePlaces;
using Sporeo.Location.Infrastructure.Providers.Nominatim;
using Sporeo.Location.Infrastructure.Providers.Wikidata;
using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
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

    private static readonly TimeSpan PlacesTotalRequestTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan PlacesAttemptTimeout = TimeSpan.FromSeconds(2);

    private static readonly string[] PlaceholderUserAgents =
    [
        "contact@example.com",
        "example.com"
    ];

    /// <summary>
    /// Adds geocoding with the Nominatim primary and Wikidata fallback providers, the readiness health check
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
        IConfiguration configuration) =>
        services.AddPostgresDbContext<LocationDbContext>(configuration, "location-db");

    /// <summary>
    /// Adds the event bus with the geocoding consumer behind the Entity Framework inbox and outbox.
    /// Requires <see cref="AddInfrastructure"/> so the consumer can resolve <see cref="IGeocodingService"/>.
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
        bus.AddEventBusOutbox<LocationDbContext>(configuration);
        bus.AddConsumer<GeocodeVenueConsumer, GeocodeVenueConsumerDefinition>();
    }

    /// <summary>
    /// Applies pending EF Core migrations for the Location database.
    /// </summary>
    /// <param name="serviceProvider">The root service provider.</param>
    /// <returns>A task that completes when migrations have been applied.</returns>
    public static Task InitializeDatabaseAsync(this IServiceProvider serviceProvider) =>
        serviceProvider.MigratePostgresAsync<LocationDbContext>();

    /// <summary>
    /// Registers the readiness health check for the upstream Nominatim status endpoint.
    /// It sends the same identifying User-Agent as the geocoding client, as the Nominatim usage policy requires.
    /// </summary>
    private static void AddGeocodingHealthChecks(this IServiceCollection services) =>
        services.AddHealthChecks()
            .AddHttpEndpoint(
                "nominatim",
                "Nominatim",
                sp => new Uri(GetNominatimOptions(sp).BaseUrl.TrimEnd('/') + "/status.php", UriKind.Absolute),
                (sp, client) => client.DefaultRequestHeaders.UserAgent.ParseAdd(GetNominatimOptions(sp).UserAgent),
                tags: ["ready"]);

    private static NominatimOptions GetNominatimOptions(IServiceProvider serviceProvider) =>
        serviceProvider.GetRequiredService<IOptions<NominatimOptions>>().Value;

    /// <summary>
    /// Adds geocoding: Nominatim as the primary provider, Wikidata as the fallback provider,
    /// the shared result cache and <see cref="IGeocodingService"/> as the fallback decorator over both.
    /// Requires <c>AddBuildingBlocksCaching</c> so the cache can resolve <c>ICacheService</c>.
    /// </summary>
    private static void AddGeocoding(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);

        services.AddSingleton<GeocodingCache>();

        services.AddNominatimGeocoding(configuration);
        services.AddWikidataGeocoding(configuration);

        services.AddTransient<IGeocodingService, FallbackGeocodingDecorator>();
    }

    private static void AddNominatimGeocoding(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSequentialProviderOptions<NominatimOptions>(configuration, NominatimOptions.SectionName)
            .ValidateOnStart();

        services.AddSequentialProviderClient<NominatimGeocodingService, NominatimOptions>("nominatim-rate-limit");
    }

    /// <summary>
    /// Adds the Wikidata fallback provider. It has no readiness health check on purpose: an unavailable fallback
    /// must not take the Location service out of rotation while Nominatim still answers.
    /// </summary>
    private static void AddWikidataGeocoding(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSequentialProviderOptions<WikidataOptions>(configuration, WikidataOptions.SectionName)
            .Validate(
                options => IsUsableList(options.VenueTypes),
                "Geocoding:Wikidata VenueTypes must contain at least one item id and no blank entries.")
            .Validate(
                options => options.EffectiveVenueTypes.All(type => ItemIdPattern.IsMatch(type)),
                "Geocoding:Wikidata VenueTypes must contain Wikidata item ids such as Q483110.")
            .Validate(
                options => IsUsableList(options.VenueKeywords),
                "Geocoding:Wikidata VenueKeywords must contain at least one keyword and no blank entries.")
            .Validate(
                options => IsUsableList(options.Languages),
                "Geocoding:Wikidata Languages must contain at least one language code and no blank entries.")
            .Validate(
                options => options.EffectiveLanguages.All(language => LanguageCodePattern.IsMatch(language)),
                "Geocoding:Wikidata Languages must contain language codes such as en or pl.")
            .ValidateOnStart();

        // Wikimedia asks API clients to send requests one at a time; one second apart also keeps a geocoding
        // (a search and an entity lookup) well under the request limits.
        services.AddSequentialProviderClient<WikidataGeocodingService, WikidataOptions>("wikidata-rate-limit");
    }

    private static readonly Regex ItemIdPattern = new(
        "^Q[1-9][0-9]*$",
        RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    private static readonly Regex LanguageCodePattern = new(
        "^[a-z]{2,3}(-[a-z]+)?$",
        RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    // An unconfigured list (null) is valid and means the default; a configured one replaces the default,
    // so it must not be empty or hold blank entries.
    private static bool IsUsableList(IReadOnlyList<string>? list) =>
        list is null || (list.Count > 0 && list.All(item => !string.IsNullOrWhiteSpace(item)));

    /// <summary>
    /// Binds the options of a sequential provider client and adds the validation the provider usage policies share.
    /// The caller adds its own rules and <c>ValidateOnStart</c>.
    /// </summary>
    private static OptionsBuilder<TOptions> AddSequentialProviderOptions<TOptions>(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName)
        where TOptions : class, ISequentialProviderOptions =>
        services.AddOptions<TOptions>()
            .Bind(configuration.GetSection(sectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => ProviderBaseUrl.IsAllowed(options.BaseUrl),
                $"{sectionName} requires an absolute HTTPS BaseUrl (HTTP only on a loopback host).")
            .Validate(
                // A missing or empty User-Agent is rejected by [Required]; this check only rules out placeholders.
                options => !PlaceholderUserAgents.Any(placeholder =>
                    options.UserAgent?.Contains(placeholder, StringComparison.OrdinalIgnoreCase) == true),
                $"{sectionName} requires a non-placeholder identifying User-Agent.")
            .Validate(
                options => options.MinRequestInterval >= TimeSpan.FromSeconds(1),
                $"{sectionName} MinRequestInterval must be at least 1 second.")
            .Validate(
                options => options.RateLimitMaxDelay >= options.MinRequestInterval,
                $"{sectionName} RateLimitMaxDelay must not be shorter than MinRequestInterval.")
            .Validate(
                options => options.RequestTimeout > TimeSpan.Zero,
                $"{sectionName} RequestTimeout must be greater than zero.");

    /// <summary>
    /// Adds the typed HTTP client of a provider that forbids parallel requests and requires a pause between them:
    /// the identifying User-Agent, a single connection, retries of <c>429 Too Many Requests</c> only, a per-attempt
    /// timeout and a <see cref="SequentialIntervalHandler"/> whose gate is shared by every handler instance of the client.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="pipelineName">The name of the resilience pipeline.</param>
    private static void AddSequentialProviderClient<TClient, TOptions>(
        this IServiceCollection services,
        string pipelineName)
        where TClient : class
        where TOptions : class, ISequentialProviderOptions
    {
        var providerClient = services.AddHttpClient<TClient>((sp, client) =>
            {
                var options = sp.GetRequiredService<IOptions<TOptions>>().Value;
                ConfigureJsonClient(client, options.BaseUrl);
                client.DefaultRequestHeaders.UserAgent.ParseAdd(options.UserAgent);
            })
            .ConfigurePrimaryHttpMessageHandler(() => CreatePrimaryHandler(maxConnectionsPerServer: 1));

        // Handlers run in registration order. The resilience handler comes first, so every attempt below it,
        // including a 429 retry, waits for its own permit: one request at a time, MinRequestInterval apart.
        // No standard resilience retries: only 429 is retried, every other failure is returned at once
        // (a Nominatim failure goes straight to the Wikidata fallback).
        providerClient.AddResilienceHandler(pipelineName, (pipeline, context) =>
            {
                var options = context.ServiceProvider.GetRequiredService<IOptions<TOptions>>().Value;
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

        // One gate per client, shared by every handler instance the factory creates.
        var clientName = providerClient.Name;
        services.AddKeyedSingleton(clientName, (sp, _) =>
        {
            var options = sp.GetRequiredService<IOptions<TOptions>>().Value;

            return new SequentialIntervalHandler.Gate(
                options.MinRequestInterval,
                options.RateLimitQueueLimit,
                sp.GetRequiredService<TimeProvider>());
        });
        providerClient.AddHttpMessageHandler(sp =>
            new SequentialIntervalHandler(sp.GetRequiredKeyedService<SequentialIntervalHandler.Gate>(clientName)));
    }

    /// <summary>
    /// Adds <see cref="ISearchService"/> backed by the Google Places API (New).
    /// </summary>
    private static void AddPlacesSearch(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<GooglePlacesOptions>()
            .Bind(configuration.GetSection(GooglePlacesOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => ProviderBaseUrl.IsAllowed(options.BaseUrl),
                "Search:Google requires an absolute HTTPS BaseUrl (HTTP only on a loopback host).")
            .ValidateOnStart();

        var placesClient = services.AddHttpClient<ISearchService, GooglePlacesSearchService>((sp, client) =>
            {
                var options = sp.GetRequiredService<IOptions<GooglePlacesOptions>>().Value;
                ConfigureJsonClient(client, options.BaseUrl);
            })
            .ConfigurePrimaryHttpMessageHandler(() => CreatePrimaryHandler());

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

            ConfigureGoogleCircuitBreaker(options.CircuitBreaker);

            options.AttemptTimeout.Timeout = PlacesAttemptTimeout;
        });

        placesClient
            .AddOutgoingRateLimit(sp =>
            {
                var options = sp.GetRequiredService<IOptions<GooglePlacesOptions>>().Value;

                return CreatePerSecondLimiter(options.RequestsPerSecond, options.RateLimitQueueLimit);
            })
            .AddApiKey<GooglePlacesOptions>(
                options => options.ApiKey,
                ApiKeyPlacement.Header("X-Goog-Api-Key"),
                "Google Places");
    }

    private static void ConfigureJsonClient(HttpClient client, string baseUrl)
    {
        client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/", UriKind.Absolute);

        // Polly owns the timeouts; HttpClient.Timeout must not compete with them or cut the retries short.
        client.Timeout = Timeout.InfiniteTimeSpan;
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    private static SocketsHttpHandler CreatePrimaryHandler(int maxConnectionsPerServer = int.MaxValue) =>
        new()
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            ConnectTimeout = TimeSpan.FromSeconds(5),
            MaxConnectionsPerServer = maxConnectionsPerServer,
            AutomaticDecompression = DecompressionMethods.All
        };

    private static TokenBucketRateLimiter CreatePerSecondLimiter(int requestsPerSecond, int queueLimit) =>
        new(new TokenBucketRateLimiterOptions
        {
            TokenLimit = requestsPerSecond,
            TokensPerPeriod = requestsPerSecond,
            ReplenishmentPeriod = TimeSpan.FromSeconds(1),
            QueueLimit = queueLimit,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst
        });

    private static void ConfigureGoogleCircuitBreaker(HttpCircuitBreakerStrategyOptions circuitBreaker)
    {
        circuitBreaker.ShouldHandle = CreateGoogleTransientPredicate();
        circuitBreaker.FailureRatio = 0.5;
        circuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
        circuitBreaker.MinimumThroughput = 10;
        circuitBreaker.BreakDuration = TimeSpan.FromSeconds(30);
    }

    /// <summary>
    /// Adds an <see cref="OutgoingRateLimitHandler"/> backed by one limiter per HTTP client, registered as a keyed
    /// singleton under the client name so every handler instance of the client draws from the same permits.
    /// </summary>
    private static IHttpClientBuilder AddOutgoingRateLimit(
        this IHttpClientBuilder builder,
        Func<IServiceProvider, RateLimiter> rateLimiterFactory)
    {
        var clientName = builder.Name;
        builder.Services.AddKeyedSingleton(clientName, (sp, _) => rateLimiterFactory(sp));

        return builder.AddHttpMessageHandler(sp =>
            new OutgoingRateLimitHandler(sp.GetRequiredKeyedService<RateLimiter>(clientName)));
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
