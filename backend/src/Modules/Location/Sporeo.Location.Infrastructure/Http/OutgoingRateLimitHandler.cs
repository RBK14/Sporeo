// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Threading.RateLimiting;

namespace Sporeo.Location.Infrastructure.Http;

/// <summary>
/// Limits outgoing requests to an external provider by waiting for a permit from a client-side
/// <see cref="RateLimiter"/> before sending. Distinct from inbound API rate limiting
/// (<c>IdentityRateLimiting</c>, <c>SearchRateLimiting</c>). When the limiter's queue is full, it answers with a
/// local <c>429 Too Many Requests</c> without calling the provider.
/// </summary>
/// <param name="rateLimiter">The limiter shared by every request of one HTTP client.</param>
internal sealed class OutgoingRateLimitHandler(RateLimiter rateLimiter) : DelegatingHandler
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
