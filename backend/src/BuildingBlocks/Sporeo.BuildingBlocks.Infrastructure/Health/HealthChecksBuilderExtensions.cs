using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Sporeo.BuildingBlocks.Infrastructure.Health;

/// <summary>
/// Registers the shared health checks.
/// </summary>
public static class HealthChecksBuilderExtensions
{
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan DefaultCacheDuration = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Adds an <see cref="HttpEndpointHealthCheck"/> with its own named HTTP client. The check is a keyed singleton
    /// under <paramref name="name"/>, so its cached result survives between health probes.
    /// A failing upstream reports <see cref="HealthStatus.Degraded"/>.
    /// </summary>
    /// <param name="builder">The health checks builder.</param>
    /// <param name="name">The health check name.</param>
    /// <param name="displayName">The upstream name used in result descriptions.</param>
    /// <param name="endpoint">Returns the URL to check.</param>
    /// <param name="configureClient">Configures the check's HTTP client, for example its headers.</param>
    /// <param name="tags">The health check tags.</param>
    /// <param name="timeout">The request timeout; 5 seconds by default.</param>
    /// <param name="cacheDuration">How long a result is reused; 60 seconds by default.</param>
    /// <returns>The same <paramref name="builder"/> instance for chaining.</returns>
    public static IHealthChecksBuilder AddHttpEndpoint(
        this IHealthChecksBuilder builder,
        string name,
        string displayName,
        Func<IServiceProvider, Uri> endpoint,
        Action<IServiceProvider, HttpClient>? configureClient = null,
        IEnumerable<string>? tags = null,
        TimeSpan? timeout = null,
        TimeSpan? cacheDuration = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentNullException.ThrowIfNull(endpoint);

        builder.Services.TryAddSingleton(TimeProvider.System);

        builder.Services.AddHttpClient(HttpEndpointHealthCheck.HttpClientName(name), (sp, client) =>
        {
            client.Timeout = timeout ?? DefaultTimeout;
            configureClient?.Invoke(sp, client);
        });

        builder.Services.AddKeyedSingleton(name, (sp, _) => new HttpEndpointHealthCheck(
            sp.GetRequiredService<IHttpClientFactory>(),
            sp.GetRequiredService<TimeProvider>(),
            name,
            displayName,
            () => endpoint(sp),
            cacheDuration ?? DefaultCacheDuration));

        return builder.Add(new HealthCheckRegistration(
            name,
            sp => sp.GetRequiredKeyedService<HttpEndpointHealthCheck>(name),
            HealthStatus.Degraded,
            tags));
    }
}
