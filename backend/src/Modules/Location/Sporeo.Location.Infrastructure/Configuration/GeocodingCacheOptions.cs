using System.ComponentModel.DataAnnotations;

namespace Sporeo.Location.Infrastructure.Configuration;

/// <summary>
/// Configuration options for the geocoding result cache shared by all geocoding providers.
/// </summary>
public sealed class GeocodingCacheOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Geocoding:Cache";

    /// <summary>
    /// Gets how long successful geocoding results remain cached.
    /// </summary>
    [Required]
    public TimeSpan FoundCacheTtl { get; init; } = TimeSpan.FromDays(90);

    /// <summary>
    /// Gets how long negative geocoding results (not found by any provider) remain cached.
    /// </summary>
    [Required]
    public TimeSpan MissCacheTtl { get; init; } = TimeSpan.FromDays(30);
}
