namespace Sporeo.Location.Infrastructure.Caching;

/// <summary>
/// Redis cache keys for the Location service venue geocoding results, shared by all geocoding providers.
/// </summary>
internal static class GeocodingCacheKeys
{
    // Version of the cached entries. Entries store no result type, so entries written before the precision policy
    // (for example the centre of a country found for a vague venue name) cannot be filtered: bumping the version
    // makes all of them unreachable. Bump it again whenever the cached data would be wrong under a new rule.
    // Keys before the precision policy had no version segment; they count as v1.
    private const string Version = "v2";

    /// <summary>
    /// Builds the cache key for the geocoding result of the specified normalized venue address.
    /// </summary>
    public static string VenueKey(string normalizedAddress) =>
        $"location:venues:{Version}:{normalizedAddress}";
}
