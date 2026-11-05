using System.ComponentModel.DataAnnotations;

namespace Sporeo.Location.Infrastructure.Configuration;

/// <summary>
/// Configuration options for the Google Geocoding API client used as the fallback provider.
/// </summary>
public sealed class GoogleGeocodingOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Geocoding:Google";

    /// <summary>
    /// Gets the Google Maps API base URL.
    /// </summary>
    [Required]
    public string BaseUrl { get; init; } = "https://maps.googleapis.com/maps/api/";

    /// <summary>
    /// Gets the Google Geocoding API key. Supplied as a secret by the AppHost, never stored in appsettings.
    /// </summary>
    [Required]
    public string ApiKey { get; init; } = string.Empty;

    /// <summary>
    /// Gets the language of the returned address; defaults to <c>en</c>. Null or empty sends no language.
    /// </summary>
    public string? Language { get; init; } = "en";

    /// <summary>
    /// Gets the maximum number of requests per second sent to Google by this process.
    /// </summary>
    [Range(1, 50)]
    public int RequestsPerSecond { get; init; } = 5;

    /// <summary>
    /// Gets how many requests may wait for a permit before further requests are rejected as rate limited.
    /// </summary>
    [Range(0, 1000)]
    public int RateLimitQueueLimit { get; init; } = 100;
}
