// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.ComponentModel.DataAnnotations;

namespace Sporeo.Location.Infrastructure.Configuration;

/// <summary>
/// Configuration options for the Google Places API (New) client used by location search.
/// </summary>
public sealed class GooglePlacesOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Search:Google";

    /// <summary>
    /// Gets the Google Places API (New) base URL.
    /// </summary>
    [Required]
    public string BaseUrl { get; init; } = "https://places.googleapis.com/v1/";

    /// <summary>
    /// Gets the Google Places API key. Supplied as a secret by the AppHost, never stored in appsettings.
    /// </summary>
    [Required]
    public string ApiKey { get; init; } = string.Empty;

    /// <summary>
    /// Gets the language of suggestions and addresses used when a request does not specify one, for example <c>en</c>.
    /// </summary>
    [Required]
    public string DefaultLanguageCode { get; init; } = "en";

    /// <summary>
    /// Gets the maximum number of requests per second sent to Google by this process.
    /// </summary>
    [Range(1, 100)]
    public int RequestsPerSecond { get; init; } = 10;

    /// <summary>
    /// Gets how many requests may wait for a permit before further requests are rejected as rate limited.
    /// </summary>
    [Range(0, 1000)]
    public int RateLimitQueueLimit { get; init; } = 100;
}
