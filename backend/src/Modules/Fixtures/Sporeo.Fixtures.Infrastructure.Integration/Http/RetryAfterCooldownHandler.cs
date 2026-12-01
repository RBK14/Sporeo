// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.Logging;

namespace Sporeo.Fixtures.Infrastructure.Integration.Http;

/// <summary>
/// Holds outgoing requests while a shared <see cref="RetryAfterCooldown"/> is active after a <c>429</c>,
/// and optionally retries the same GET after the cooldown. Outside Polly so waiting does not take a concurrency
/// slot, total-timeout budget, or rate-limit token.
/// </summary>
internal sealed class RetryAfterCooldownHandler(
    RetryAfterCooldown cooldown,
    TimeProvider timeProvider,
    bool waitForCooldown,
    ILogger<RetryAfterCooldownHandler> logger) : DelegatingHandler
{
    internal const int MaxRetries = 2;
    internal static readonly TimeSpan DefaultRetryAfter = TimeSpan.FromMinutes(2);
    internal static readonly TimeSpan MaxRetryAfter = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan MinRetryAfter = TimeSpan.FromSeconds(1);

    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        // The API key handler below writes the key into this same request, so after sending its URI holds the key.
        var loggedUri = request.RequestUri;

        for (var attempt = 0; ; attempt++)
        {
            var remaining = cooldown.Remaining;
            if (remaining > TimeSpan.Zero)
            {
                if (!waitForCooldown)
                    return CreateSyntheticTooManyRequests(request, remaining);

                logger.LogDebug(
                    "Waiting {Remaining} for Retry-After cooldown before {Method} {Uri}.",
                    remaining,
                    request.Method,
                    loggedUri);

                await Task.Delay(remaining, timeProvider, cancellationToken);
            }

            var response = await base.SendAsync(request, cancellationToken);

            if (response.StatusCode != HttpStatusCode.TooManyRequests)
                return response;

            var retryAfter = ResolveRetryAfter(response);
            cooldown.Extend(retryAfter);

            logger.LogWarning(
                "Provider returned 429 for {Method} {Uri}. Cooldown extended by {RetryAfter} (attempt {Attempt}/{MaxAttempts}).",
                request.Method,
                loggedUri,
                retryAfter,
                attempt + 1,
                MaxRetries + 1);

            if (!waitForCooldown || attempt >= MaxRetries)
                return response;

            response.Dispose();
        }
    }

    private static HttpResponseMessage CreateSyntheticTooManyRequests(
        HttpRequestMessage request,
        TimeSpan retryAfter)
    {
        var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests)
        {
            RequestMessage = request
        };
        response.Headers.RetryAfter = new RetryConditionHeaderValue(retryAfter);
        return response;
    }

    private TimeSpan ResolveRetryAfter(HttpResponseMessage response)
    {
        var header = response.Headers.RetryAfter;
        if (header is null)
            return DefaultRetryAfter;

        if (header.Delta is { } delta)
            return Clamp(delta);

        if (header.Date is { } date)
            return Clamp(date - timeProvider.GetUtcNow());

        return DefaultRetryAfter;
    }

    private static TimeSpan Clamp(TimeSpan value)
    {
        if (value < MinRetryAfter)
            return MinRetryAfter;

        if (value > MaxRetryAfter)
            return MaxRetryAfter;

        return value;
    }
}
