using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Sporeo.BuildingBlocks.Api.RateLimiting;

/// <summary>
/// The parts of a per-client rate limit that the gateway and the services share: the partition of a client and
/// the Retry-After of a rejection. The policies, the partition keys and the body of the 429 stay with each host.
/// </summary>
public static class SlidingWindowRateLimiting
{
    /// <summary>
    /// Creates the partition of one client. Requests over the limit are rejected at once, never queued.
    /// </summary>
    /// <param name="key">The key of the client, e.g. its address.</param>
    /// <param name="limit">The limit of the client.</param>
    /// <returns>The partition of the client.</returns>
    public static RateLimitPartition<string> CreatePartition(string key, SlidingWindowLimit limit) =>
        RateLimitPartition.GetSlidingWindowLimiter(key, _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = limit.PermitLimit,
            Window = limit.Window,
            SegmentsPerWindow = limit.SegmentsPerWindow,
            QueueLimit = 0
        });

    /// <summary>
    /// Sets the Retry-After header of a rejected request, in whole seconds and at least one. The sliding window
    /// limiter reports no retry-after, so <paramref name="fallback"/>, the segment length of the limit, is used then.
    /// </summary>
    /// <param name="context">The context of the rejection.</param>
    /// <param name="fallback">The wait when the lease reports none; <see langword="null"/> leaves the header out.</param>
    public static void SetRetryAfter(OnRejectedContext context, TimeSpan? fallback)
    {
        var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var reported) ? reported : fallback;

        if (retryAfter is { } wait)
        {
            context.HttpContext.Response.Headers.RetryAfter =
                Math.Max(1, (int)Math.Ceiling(wait.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        }
    }
}
