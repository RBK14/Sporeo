// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.ComponentModel.DataAnnotations;

namespace Sporeo.Location.Infrastructure.Configuration;

/// <summary>
/// Configuration options for the Nominatim geocoding client.
/// </summary>
public sealed class NominatimOptions : ISequentialProviderOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Geocoding:Nominatim";

    /// <summary>
    /// Gets the geocoding endpoint base URL. Prefer a self-hosted or commercial instance for production batch enrichment.
    /// </summary>
    [Required]
    public string BaseUrl { get; init; } = "https://nominatim.openstreetmap.org";

    /// <summary>
    /// Gets the identifying User-Agent required by Nominatim usage policy.
    /// </summary>
    [Required, MinLength(8)]
    public string UserAgent { get; init; } = "Sporeo/1.0 (location-api; contact@sporeo.app)";

    /// <summary>
    /// Gets the language of the returned address, sent as <c>accept-language</c>; defaults to <c>en</c>.
    /// Without it Nominatim returns local names (for example <c>España</c>), which differ from the provider's country names.
    /// Null or empty sends no language.
    /// </summary>
    public string? Language { get; init; } = "en";

    /// <summary>
    /// Gets the minimum interval between geocoding requests for the process-wide limiter.
    /// Must be at least one second to comply with Nominatim usage policy.
    /// </summary>
    public TimeSpan MinRequestInterval { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Gets how many requests may wait for their turn before further requests are rejected as rate limited.
    /// </summary>
    [Range(1, 10000)]
    public int RateLimitQueueLimit { get; init; } = 1000;

    /// <summary>
    /// Gets how many times a request answered with <c>429 Too Many Requests</c> is retried
    /// before <c>Geocoding.RateLimited</c> is returned and the message is redelivered later.
    /// Rate-limited requests are never handed over to the fallback provider.
    /// </summary>
    [Range(0, 10)]
    public int RateLimitRetryCount { get; init; } = 3;

    /// <summary>
    /// Gets the longest wait before retrying a rate-limited request, including a wait requested by <c>Retry-After</c>.
    /// </summary>
    public TimeSpan RateLimitMaxDelay { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Gets the timeout of a single HTTP attempt.
    /// </summary>
    public TimeSpan RequestTimeout { get; init; } = TimeSpan.FromSeconds(15);
}
