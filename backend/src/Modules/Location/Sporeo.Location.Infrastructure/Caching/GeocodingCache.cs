// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Caching;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Location.Core.Common;
using Sporeo.Location.Core.Geocoding.Model;
using Sporeo.Location.Infrastructure.Providers;
using Errors = Sporeo.Location.Core.Common.Errors;

namespace Sporeo.Location.Infrastructure.Caching;

/// <summary>
/// Redis cache of geocoding results shared by all geocoding providers.
/// A venue found by any provider is stored under the same normalized address key.
/// </summary>
internal sealed class GeocodingCache(ICacheService cacheService)
{
    // Version of the cached entries. Entries store no result type, so entries written before the precision policy
    // (for example the centre of a country found for a vague venue name) cannot be filtered: bumping the version
    // makes all of them unreachable. Bump it again whenever the cached data would be wrong under a new rule.
    // Keys before the precision policy had no version segment; they count as v1.
    // v3 replaced the Google Geocoding fallback with Wikidata: entries written before it are no longer read, because
    // Google results may not be kept beyond the 30 days its terms allow, and misses cached before Wikidata was asked
    // must not block it.
    private const string Version = "v3";

    private static readonly TimeSpan FoundCacheTtl = TimeSpan.FromDays(90);
    private static readonly TimeSpan MissCacheTtl = TimeSpan.FromDays(30);

    /// <summary>
    /// Builds the cache key of the venue from its normalized address.
    /// </summary>
    public static string CreateKey(
        string venueName,
        string? street,
        string? city,
        string? country) =>
        $"location:venues:{Version}:{GeocodingAddressNormalizer.Normalize(venueName, street, city, country)}";

    /// <summary>
    /// Reads the cached outcome for the key.
    /// </summary>
    /// <param name="key">The cache key from <see cref="CreateKey"/>.</param>
    /// <param name="ignoreCachedMiss">When <see langword="true"/>, a cached miss is treated as absent so providers are asked again.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// <see langword="null"/> when providers must be asked; otherwise the cached location,
    /// <c>Geocoding.NotFound</c> for a cached miss or <c>Geocoding.ParseError</c> for an unreadable entry.
    /// </returns>
    public async Task<Result<GeocodedLocation>?> GetAsync(
        string key,
        bool ignoreCachedMiss,
        CancellationToken cancellationToken)
    {
        var cached = await cacheService.GetAsync<GeocodingCacheEntry>(key, cancellationToken);
        if (cached is null)
            return null;

        if (!cached.IsFound)
            return ignoreCachedMiss ? null : Result.Failure<GeocodedLocation>(Errors.Geocoding.NotFound);

        var cachedLocation = TryMapCachedLocation(cached);
        if (cachedLocation is null)
            return Result.Failure<GeocodedLocation>(Errors.Geocoding.ParseError);

        return Result.Success(cachedLocation);
    }

    /// <summary>
    /// Stores a location found by <paramref name="provider"/>.
    /// </summary>
    public Task SetFoundAsync(
        string key,
        GeocodedLocation location,
        string provider,
        CancellationToken cancellationToken) =>
        cacheService.SetAsync(
            key,
            GeocodingCacheEntry.Found(location, provider),
            FoundCacheTtl,
            cancellationToken);

    /// <summary>
    /// Stores a miss, so the venue is not looked up again until the miss expires or a retry ignores it.
    /// </summary>
    public Task SetMissAsync(string key, CancellationToken cancellationToken) =>
        cacheService.SetAsync(
            key,
            GeocodingCacheEntry.Miss(),
            MissCacheTtl,
            cancellationToken);

    /// <summary>
    /// Primitive cache payload for Redis JSON serialization.
    /// Model records (<see cref="Coordinates"/>, <see cref="GeocodingAddress"/>) are not System.Text.Json-friendly.
    /// </summary>
    internal sealed record GeocodingCacheEntry(
        bool IsFound,
        double? Latitude,
        double? Longitude,
        string? Street,
        string? City,
        string? Country,
        string? Provider = null)
    {
        public static GeocodingCacheEntry Miss() =>
            new(false, null, null, null, null, null);

        public static GeocodingCacheEntry Found(GeocodedLocation location, string provider) =>
            new(
                true,
                location.Coordinates.Latitude,
                location.Coordinates.Longitude,
                location.Address?.Street,
                location.Address?.City,
                location.Address?.Country,
                provider);
    }

    private static GeocodedLocation? TryMapCachedLocation(GeocodingCacheEntry cached)
    {
        if (cached.Latitude is null || cached.Longitude is null)
            return null;

        var coordinatesResult = Coordinates.Create(cached.Latitude.Value, cached.Longitude.Value);
        if (coordinatesResult.IsFailure)
            return null;

        var address = GeocodingAddress.TryCreate(cached.Street, cached.City, cached.Country);

        return new GeocodedLocation(coordinatesResult.Value, address);
    }
}
