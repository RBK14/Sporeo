using System.Threading.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Sporeo.BuildingBlocks.Infrastructure.Http;

/// <summary>
/// Adds the shared outgoing request handlers to an HTTP client.
/// </summary>
public static class HttpClientBuilderExtensions
{
    /// <summary>
    /// Adds an <see cref="ApiKeyHandler"/> that reads the key from <typeparamref name="TOptions"/> on every request.
    /// </summary>
    /// <remarks>
    /// The factory logs each request twice: outside the handlers of the client, before the key is set, and once more
    /// right before sending, with the key in the URI or the headers. The inner log of the client is turned off, so only
    /// the outer one, without the key, remains. Only a rule for the very same category
    /// (<c>System.Net.Http.HttpClient.{name}.ClientHandler</c>) turns it back on.
    /// </remarks>
    /// <typeparam name="TOptions">The options type holding the key.</typeparam>
    /// <param name="builder">The HTTP client builder.</param>
    /// <param name="apiKeySelector">Selects the key from the current options value.</param>
    /// <param name="placement">Where the key goes in the request.</param>
    /// <param name="providerName">The provider name used in error messages.</param>
    /// <returns>The same <paramref name="builder"/> instance for chaining.</returns>
    public static IHttpClientBuilder AddApiKey<TOptions>(
        this IHttpClientBuilder builder,
        Func<TOptions, string?> apiKeySelector,
        ApiKeyPlacement placement,
        string providerName)
        where TOptions : class
    {
        ArgumentNullException.ThrowIfNull(apiKeySelector);
        ArgumentNullException.ThrowIfNull(placement);
        ArgumentException.ThrowIfNullOrWhiteSpace(providerName);

        builder.Services.Configure<LoggerFilterOptions>(options =>
            options.AddFilter($"System.Net.Http.HttpClient.{builder.Name}.ClientHandler", LogLevel.None));

        return builder.AddHttpMessageHandler(sp =>
        {
            var options = sp.GetRequiredService<IOptionsMonitor<TOptions>>();

            return new ApiKeyHandler(() => apiKeySelector(options.CurrentValue), placement, providerName);
        });
    }

    /// <summary>
    /// Adds a <see cref="RateLimitingHandler"/> backed by one limiter per HTTP client, registered as a keyed singleton
    /// under the client name so every handler instance of the client draws from the same permits.
    /// </summary>
    /// <param name="builder">The HTTP client builder.</param>
    /// <param name="rateLimiterFactory">Creates the client's limiter once.</param>
    /// <returns>The same <paramref name="builder"/> instance for chaining.</returns>
    public static IHttpClientBuilder AddRateLimiting(
        this IHttpClientBuilder builder,
        Func<IServiceProvider, RateLimiter> rateLimiterFactory)
    {
        ArgumentNullException.ThrowIfNull(rateLimiterFactory);

        var clientName = builder.Name;
        builder.Services.AddKeyedSingleton(clientName, (sp, _) => rateLimiterFactory(sp));

        return builder.AddHttpMessageHandler(sp =>
            new RateLimitingHandler(sp.GetRequiredKeyedService<RateLimiter>(clientName)));
    }
}
