namespace Sporeo.Location.Infrastructure.Caching;

/// <summary>
/// Redis cache keys for the Location service venue geocoding results, shared by all geocoding providers.
/// </summary>
internal static class GeocodingCacheKeys
{
    /// <summary>
    /// Builds the cache key for the geocoding result of the specified normalized venue address.
    /// </summary>
    public static string VenueKey(string normalizedAddress) =>
        $"location:venues:{normalizedAddress}";
}
