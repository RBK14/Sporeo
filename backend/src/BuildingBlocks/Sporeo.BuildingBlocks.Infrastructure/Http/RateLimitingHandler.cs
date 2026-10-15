using System.Net;
using System.Threading.RateLimiting;

namespace Sporeo.BuildingBlocks.Infrastructure.Http;

/// <summary>
/// Waits for a permit from a client-side <see cref="RateLimiter"/> before sending each request.
/// When the limiter's queue is full, it answers with a local <c>429 Too Many Requests</c> without calling the provider.
/// </summary>
/// <param name="rateLimiter">The limiter shared by every request of one HTTP client.</param>
public sealed class RateLimitingHandler(RateLimiter rateLimiter) : DelegatingHandler
{
    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        using var lease = await rateLimiter.AcquireAsync(1, cancellationToken);

        if (!lease.IsAcquired)
            return new HttpResponseMessage(HttpStatusCode.TooManyRequests) { RequestMessage = request };

        return await base.SendAsync(request, cancellationToken);
    }
}
