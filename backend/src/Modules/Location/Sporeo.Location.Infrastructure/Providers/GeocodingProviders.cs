namespace Sporeo.Location.Infrastructure.Providers;

/// <summary>
/// Names of the geocoding providers, recorded in cache entries and logs.
/// </summary>
internal static class GeocodingProviders
{
    /// <summary>
    /// The primary provider, OpenStreetMap Nominatim.
    /// </summary>
    public const string Nominatim = "nominatim";

    /// <summary>
    /// The fallback provider, Google Geocoding API.
    /// </summary>
    public const string Google = "google";
}
