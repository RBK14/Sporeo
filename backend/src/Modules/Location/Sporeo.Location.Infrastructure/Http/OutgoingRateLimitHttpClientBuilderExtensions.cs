using System.Threading.RateLimiting;
using Microsoft.Extensions.DependencyInjection;

namespace Sporeo.Location.Infrastructure.Http;

/// <summary>
/// Adds Location outgoing rate-limit handlers to an HTTP client.
/// </summary>
internal static class OutgoingRateLimitHttpClientBuilderExtensions
{
    /// <summary>
    /// Adds an <see cref="OutgoingRateLimitHandler"/> backed by one limiter per HTTP client, registered as a keyed
    /// singleton under the client name so every handler instance of the client draws from the same permits.
    /// </summary>
    /// <param name="builder">The HTTP client builder.</param>
    /// <param name="rateLimiterFactory">Creates the client's limiter once.</param>
    /// <returns>The same <paramref name="builder"/> instance for chaining.</returns>
    public static IHttpClientBuilder AddOutgoingRateLimit(
        this IHttpClientBuilder builder,
        Func<IServiceProvider, RateLimiter> rateLimiterFactory)
    {
        ArgumentNullException.ThrowIfNull(rateLimiterFactory);

        var clientName = builder.Name;
        builder.Services.AddKeyedSingleton(clientName, (sp, _) => rateLimiterFactory(sp));

        return builder.AddHttpMessageHandler(sp =>
            new OutgoingRateLimitHandler(sp.GetRequiredKeyedService<RateLimiter>(clientName)));
    }
}
