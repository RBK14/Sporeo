using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Infrastructure;
using Sporeo.Location.Core.Geocoding.Abstractions;
using Sporeo.Location.Infrastructure.Configuration;
using Sporeo.BuildingBlocks.Infrastructure.Health;
using Sporeo.BuildingBlocks.Infrastructure.Http;
using Sporeo.Location.Infrastructure.Messaging.EventBus;
using Sporeo.Location.Infrastructure.Persistence;
using Sporeo.Location.Infrastructure.Providers.Nominatim;
using System.Net;
using System.Net.Http.Headers;

namespace Sporeo.Location.Infrastructure;

/// <summary>
/// Registers Location infrastructure services: the Nominatim geocoding client, its health check,
/// the Location database and the event bus.
/// </summary>
public static class DependencyInjection
{
    private static readonly TimeSpan InboxDuplicateDetectionWindow = TimeSpan.FromDays(1);

    private static readonly string[] PlaceholderUserAgents =
    [
        "contact@example.com",
        "example.com"
    ];

    /// <summary>
    /// Adds the Nominatim geocoding client, its rate limiter and its readiness health check.
    /// Requires <c>AddBuildingBlocksCaching</c> so <see cref="IGeocodingService"/> can resolve <c>ICacheService</c>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddLocationInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddGeocoding(configuration);
        services.AddGeocodingHealthChecks();

        return services;
    }

    /// <summary>
    /// Adds the Location database, which holds the MassTransit inbox and outbox.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration containing the <c>location-db</c> connection string.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the <c>location-db</c> connection string is missing or blank.</exception>
    public static IServiceCollection AddLocationDatabase(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("location-db");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Connection string 'location-db' was not found.");
        }

        services.AddDbContext<LocationDbContext>(options => options.ConfigureLocationSqlServer(connectionString));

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
    public static IServiceCollection AddLocationEventBus(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddLocationDatabase(configuration);

        services.AddBuildingBlocksEventBus(configuration, "location", ConfigureLocationBus);

        return services;
    }

    /// <summary>
    /// Registers the Entity Framework inbox and outbox and the geocoding consumer on the bus.
    /// </summary>
    /// <param name="bus">The bus registration to configure.</param>
    internal static void ConfigureLocationBus(IBusRegistrationConfigurator bus)
    {
        bus.AddEntityFrameworkOutbox<LocationDbContext>(outbox =>
        {
            outbox.UseSqlServer();

            // Must outlast the sender's retries: the Fixtures outbox may send the same command again
            // tens of minutes later, and the inbox recognizes it only while its state is kept.
            outbox.DuplicateDetectionWindow = InboxDuplicateDetectionWindow;
        });

        bus.AddConsumer<GeocodeVenueConsumer, GeocodeVenueConsumerDefinition>();
    }

    /// <summary>
    /// Applies pending EF Core migrations for the Location database.
    /// </summary>
    /// <param name="serviceProvider">The root service provider.</param>
    /// <returns>A task that completes when migrations have been applied.</returns>
    public static async Task InitializeLocationDatabaseAsync(this IServiceProvider serviceProvider)
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LocationDbContext>();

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

    /// <summary>
    /// Adds the Nominatim geocoding client and its rate limiter.
    /// Requires <c>AddBuildingBlocksCaching</c> so <see cref="IGeocodingService"/> can resolve <c>ICacheService</c>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddGeocoding(
        this IServiceCollection services,
    private static NominatimOptions GetNominatimOptions(IServiceProvider serviceProvider) =>
        serviceProvider.GetRequiredService<IOptions<NominatimOptions>>().Value;

        IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);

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
                options => options.FoundCacheTtl > TimeSpan.Zero && options.MissCacheTtl > TimeSpan.Zero,
                "Geocoding:Nominatim cache TTLs must be greater than zero.")
            .ValidateOnStart();

        services.AddSingleton<IGeocodingRateLimiter, NominatimRateLimiter>();

        services.AddHttpClient<IGeocodingService, NominatimGeocodingService>((sp, client) =>
            {
                var options = sp.GetRequiredService<IOptions<NominatimOptions>>().Value;
                client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/", UriKind.Absolute);
                client.Timeout = TimeSpan.FromSeconds(15);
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
        // No standard resilience retries: Nominatim cadence is owned by GeocodingRateLimiter.

        return services;
    }
}
