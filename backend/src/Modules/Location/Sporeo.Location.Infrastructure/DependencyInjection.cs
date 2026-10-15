using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Sporeo.Location.Core.Geocoding.Abstractions;
using Sporeo.Location.Infrastructure.Configuration;
using Sporeo.Location.Infrastructure.Health;
using Sporeo.Location.Infrastructure.Providers.Nominatim;
using System.Net;
using System.Net.Http.Headers;

namespace Sporeo.Location.Infrastructure;

/// <summary>
/// Registers Location infrastructure services: the Nominatim geocoding client and its health check.
/// </summary>
public static class DependencyInjection
{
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
    /// Registers the readiness health check for the upstream Nominatim endpoint.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddGeocodingHealthChecks(this IServiceCollection services)
    {
        services.AddHttpClient(NominatimHealthCheck.HttpClientName, client =>
        {
            client.Timeout = TimeSpan.FromSeconds(5);
        });

        services.AddHealthChecks()
            .AddCheck<NominatimHealthCheck>("nominatim", tags: ["ready"]);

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
