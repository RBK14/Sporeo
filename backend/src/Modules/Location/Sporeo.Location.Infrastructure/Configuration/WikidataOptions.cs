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

    /// <summary>
    /// Gets the Wikidata item ids accepted as an instance of (<c>P31</c>) a venue: stadium, association football
    /// stadium, sports venue and arena by default. A candidate of any of these types is a venue.
    /// </summary>
    public string[] VenueTypes { get; init; } = ["Q483110", "Q1154710", "Q1076486", "Q641226"];

    /// <summary>
    /// Gets the words that mark a candidate as a venue when its English label or description contains one of them
    /// (case-insensitive). They catch venues typed more specifically than <see cref="VenueTypes"/>.
    /// </summary>
    public string[] VenueKeywords { get; init; } =
    [
        "stadium", "stadion", "arena", "ground", "park", "field", "hall", "venue", "estadio", "stade", "stadio",
        "circuit", "racing", "raceway", "track", "boisko", "sports"
    ];
}
