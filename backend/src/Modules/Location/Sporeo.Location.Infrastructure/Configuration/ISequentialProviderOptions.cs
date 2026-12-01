// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Location.Infrastructure.Configuration;

/// <summary>
/// Settings of a provider client that sends one request at a time, a minimum interval apart, identifies itself with
/// a User-Agent and retries only <c>429 Too Many Requests</c> (Nominatim, Wikidata).
/// </summary>
internal interface ISequentialProviderOptions
{
    /// <summary>
    /// Gets the provider base URL.
    /// </summary>
    string BaseUrl { get; }

    /// <summary>
    /// Gets the identifying User-Agent required by the provider's usage policy.
    /// </summary>
    string UserAgent { get; }

    /// <summary>
    /// Gets the minimum interval between requests for the process-wide limiter.
    /// </summary>
    TimeSpan MinRequestInterval { get; }

    /// <summary>
    /// Gets how many requests may wait for their turn before further requests are rejected as rate limited.
    /// </summary>
    int RateLimitQueueLimit { get; }

    /// <summary>
    /// Gets how many times a request answered with <c>429 Too Many Requests</c> is retried.
    /// </summary>
    int RateLimitRetryCount { get; }

    /// <summary>
    /// Gets the longest wait before retrying a rate-limited request, including a wait requested by <c>Retry-After</c>.
    /// </summary>
    TimeSpan RateLimitMaxDelay { get; }

    /// <summary>
    /// Gets the timeout of a single HTTP attempt.
    /// </summary>
    TimeSpan RequestTimeout { get; }
}
