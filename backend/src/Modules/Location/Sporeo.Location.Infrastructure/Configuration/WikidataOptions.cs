// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.ComponentModel.DataAnnotations;

namespace Sporeo.Location.Infrastructure.Configuration;

/// <summary>
/// Configuration options for the Wikidata client used as the fallback geocoding provider.
/// </summary>
public sealed class WikidataOptions : ISequentialProviderOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Geocoding:Wikidata";

    /// <summary>
    /// Gets the MediaWiki base URL of Wikidata; the requests go to its <c>api.php</c>.
    /// </summary>
    [Required]
    public string BaseUrl { get; init; } = "https://www.wikidata.org/w/";

    /// <summary>
    /// Gets the identifying User-Agent required by the Wikimedia User-Agent policy. It must name a contact:
    /// without one Wikimedia limits the client to 10 requests per minute or rejects it with <c>403 Forbidden</c>.
    /// </summary>
    [Required, MinLength(8)]
    public string UserAgent { get; init; } = "Sporeo/1.0 (location-api; contact@sporeo.app)";

    /// <summary>
    /// Gets the minimum interval between Wikidata requests for the process-wide limiter.
    /// Must be at least one second: Wikimedia asks for serial requests, and one second keeps a geocoding
    /// (two requests) well under its limits.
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
    /// </summary>
    [Range(0, 10)]
    public int RateLimitRetryCount { get; init; } = 3;

    /// <summary>
    /// Gets the longest wait before retrying a rate-limited request, including a wait requested by <c>Retry-After</c>.
    /// </summary>
    public TimeSpan RateLimitMaxDelay { get; init; } = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Gets the timeout of a single HTTP attempt.
    /// </summary>
    public TimeSpan RequestTimeout { get; init; } = TimeSpan.FromSeconds(15);

    // The three lists below default to null and are resolved through the Effective* members. A non-null default array
    // would not work: the configuration binder appends configured items to an existing array, so the defaults could
    // never be narrowed from appsettings.

    /// <summary>
    /// The venue types used when <see cref="VenueTypes"/> is not configured: stadium, association football
    /// stadium, sports venue and arena.
    /// </summary>
    public static readonly IReadOnlyList<string> DefaultVenueTypes = ["Q483110", "Q1154710", "Q1076486", "Q641226"];

    /// <summary>
    /// The venue keywords used when <see cref="VenueKeywords"/> is not configured.
    /// </summary>
    public static readonly IReadOnlyList<string> DefaultVenueKeywords =
    [
        "stadium", "stadion", "arena", "ground", "park", "field", "hall", "venue", "estadio", "stade", "stadio",
        "circuit", "racing", "raceway", "track", "boisko", "sports"
    ];

    /// <summary>
    /// The languages used when <see cref="Languages"/> is not configured.
    /// </summary>
    public static readonly IReadOnlyList<string> DefaultLanguages = ["en", "pl"];

    /// <summary>
    /// Gets the Wikidata item ids accepted as an instance of (<c>P31</c>) a venue. A candidate of any of these types
    /// is a venue. A configured list replaces <see cref="DefaultVenueTypes"/> instead of extending it;
    /// <see langword="null"/> means the default.
    /// </summary>
    public IReadOnlyList<string>? VenueTypes { get; init; }

    /// <summary>
    /// Gets the words that mark a candidate as a venue when its label or description in one of the
    /// <see cref="Languages"/> contains one of them (case-insensitive). They catch venues typed more specifically
    /// than <see cref="VenueTypes"/>. A configured list replaces <see cref="DefaultVenueKeywords"/> instead of
    /// extending it; <see langword="null"/> means the default.
    /// </summary>
    public IReadOnlyList<string>? VenueKeywords { get; init; }

    /// <summary>
    /// Gets the languages of the labels and descriptions requested from Wikidata and searched for venue keywords.
    /// A configured list replaces <see cref="DefaultLanguages"/> instead of extending it;
    /// <see langword="null"/> means the default.
    /// </summary>
    public IReadOnlyList<string>? Languages { get; init; }

    /// <summary>
    /// Gets <see cref="VenueTypes"/>, or <see cref="DefaultVenueTypes"/> when it is not configured.
    /// </summary>
    internal IReadOnlyList<string> EffectiveVenueTypes => VenueTypes ?? DefaultVenueTypes;

    /// <summary>
    /// Gets <see cref="VenueKeywords"/>, or <see cref="DefaultVenueKeywords"/> when it is not configured.
    /// </summary>
    internal IReadOnlyList<string> EffectiveVenueKeywords => VenueKeywords ?? DefaultVenueKeywords;

    /// <summary>
    /// Gets <see cref="Languages"/>, or <see cref="DefaultLanguages"/> when it is not configured.
    /// </summary>
    internal IReadOnlyList<string> EffectiveLanguages => Languages ?? DefaultLanguages;
}
