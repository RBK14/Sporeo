// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.ComponentModel.DataAnnotations;

namespace Sporeo.Fixtures.Infrastructure.Integration.Configuration;

/// <summary>
/// Configuration options for TheSportsDB HTTP client.
/// </summary>
public sealed class TheSportsDbOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "ExternalProviders:TheSportsDb";

    /// <summary>
    /// Gets the HTTPS base URL of TheSportsDB API (without API key segment).
    /// </summary>
    [Required]
    public string BaseUrl { get; init; } = string.Empty;

    /// <summary>
    /// Gets the API key. Must be supplied via environment variables, user secrets, or a secret store.
    /// </summary>
    [Required]
    public string ApiKey { get; init; } = string.Empty;

    /// <summary>
    /// Gets the smoothed request rate for the client-side token bucket (one token every
    /// <c>60 s / RequestsPerMinute</c>). Range 1–1000 so a premium key only needs a config change.
    /// </summary>
    /// <remarks>
    /// The free-key Cloudflare limit measured at ~11 requests/min per IP (error 1015, <c>Retry-After</c> ~110 s),
    /// not the documented 30. The worst case within a 60 s window is the token saved while idle, plus
    /// RequestsPerMinute, plus one health-check request: 1 + 9 + 1 = 11 with the default. Before raising this for
    /// another key, measure the Cloudflare window on the same IP.
    /// </remarks>
    [Range(1, 1000)]
    public int RequestsPerMinute { get; init; } = 9;
}
