// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.BuildingBlocks.Api.RateLimiting;

/// <summary>
/// The parts of a per-client rate limit that the gateway and the services share: the partition of a client and
/// the 429 of a rejection. The policies and the partition keys stay with each host.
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

    /// <summary>
    /// Writes the 429 of a rejected request: the Retry-After header and a ProblemDetails with the code of the error.
    /// </summary>
    /// <param name="context">The context of the rejection.</param>
    /// <param name="error">The error that tells the client it is rate limited.</param>
    /// <param name="retryAfter">The wait when the lease reports none; see <see cref="SetRetryAfter"/>.</param>
    public static async ValueTask WriteRejectionAsync(OnRejectedContext context, Error error, TimeSpan? retryAfter)
    {
        var httpContext = context.HttpContext;

        SetRetryAfter(context, retryAfter);

        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Too Many Requests",
            Detail = error.Message,
            Instance = httpContext.Request.Path
        };
        problemDetails.Extensions[CodedProblemDetailsExtensions.CodeExtension] = error.Code;

        await httpContext.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails
        });
    }
}
