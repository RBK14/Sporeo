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
    /// The default loggers of the factory are removed: one of them logs the request right before sending, with the key
    /// in the URI or the headers, and a log filter cannot keep it out, since a rule of a single logging provider
    /// overrides it. They are replaced by <see cref="ApiKeyHttpClientLogger"/>, which logs from outside the handlers of
    /// the client, before the key is set, and leaves out the query; the logging configuration sets only its level
    /// (category <c>System.Net.Http.HttpClient.{name}.LogicalHandler</c>). Loggers added to the client before this call
    /// are removed too.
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

        var loggerCategory = $"System.Net.Http.HttpClient.{builder.Name}.LogicalHandler";

        return builder
            .AddHttpMessageHandler(sp =>
            {
                var options = sp.GetRequiredService<IOptionsMonitor<TOptions>>();

                return new ApiKeyHandler(() => apiKeySelector(options.CurrentValue), placement, providerName);
            })
            .RemoveAllLoggers()
            .AddLogger(
                sp => new ApiKeyHttpClientLogger(sp.GetRequiredService<ILoggerFactory>().CreateLogger(loggerCategory)),
                wrapHandlersPipeline: true);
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
