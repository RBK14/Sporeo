// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.Logging;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Location.Core.Geocoding.Abstractions;
using Sporeo.Location.Core.Geocoding.Model;
using Sporeo.Location.Infrastructure.Caching;
using Sporeo.Location.Infrastructure.Providers.Nominatim;
using Sporeo.Location.Infrastructure.Providers.Wikidata;
using Errors = Sporeo.Location.Core.Common.Errors;

namespace Sporeo.Location.Infrastructure.Providers;

/// <summary>
/// Geocodes venues with Nominatim and falls back to Wikidata when Nominatim cannot locate the venue.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Results of both providers share one cache, keyed by the normalized venue address.</item>
/// <item>A rate-limited Nominatim request is not handed over to Wikidata: it is returned as
/// <c>Geocoding.RateLimited</c> so the message is redelivered once the limit resets.</item>
/// <item>When Wikidata rejects the request because of its configuration (<c>Geocoding.ProviderRejected</c>, for example
/// a User-Agent the Wikimedia policy refuses),
/// the Nominatim outcome is returned instead: a venue Nominatim did not find stays not found rather than being
/// retried against a fallback that cannot answer, and a transient Nominatim error is still retried.</item>
/// <item>A result that only locates an area (<c>Geocoding.Imprecise</c>) from Nominatim falls back to Wikidata, and when
/// Wikidata finds no venue either, the venue stays unlocated. Wikidata reports a venue or not found, never an area.</item>
/// <item>A miss is cached when Nominatim reports not found or imprecise and Wikidata reports not found.
/// It is reported as <c>Geocoding.Imprecise</c> when Nominatim found only an area. The cached miss stores no
/// type, so a later cache hit reports it as not found; a retry skips the cached miss and asks the providers again.
/// A fallback that reported areas would need this miss rule widened.</item>
/// </list>
/// </remarks>
internal sealed class FallbackGeocodingDecorator(
    NominatimGeocodingService primary,
    WikidataGeocodingService fallback,
    GeocodingCache cache,
    ILogger<FallbackGeocodingDecorator> logger) : IGeocodingService
{
    /// <summary>
    /// Provider name recorded for results found by the primary provider, OpenStreetMap Nominatim.
    /// </summary>
    internal const string NominatimProvider = "nominatim";

    /// <summary>
    /// Provider name recorded for results found by the fallback provider, Wikidata.
    /// </summary>
    internal const string WikidataProvider = "wikidata";

    /// <inheritdoc />
    public async Task<Result<GeocodedLocation>> GetVenueLocationAsync(
        string venueName,
        string? street,
        string? city,
        string? country,
        bool ignoreCachedMiss = false,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = GeocodingCache.CreateKey(venueName, street, city, country);

        // A retry asks the providers again; its outcome replaces the cached miss below.
        var cached = await cache.GetAsync(cacheKey, ignoreCachedMiss, cancellationToken);
        if (cached is not null)
            return cached;

        var primaryResult = await primary.GetVenueLocationAsync(
            venueName, street, city, country, cancellationToken);

        if (primaryResult.IsSuccess)
            return await CacheFoundAsync(cacheKey, primaryResult, NominatimProvider, venueName, cancellationToken);

        if (primaryResult.Error.Code == Errors.Geocoding.RateLimited.Code)
        {
            logger.LogWarning(
                "Nominatim is still rate limiting after retries for venue {VenueName}; the request will be redelivered instead of falling back to Wikidata.",
                venueName);
            return primaryResult;
        }

        logger.LogWarning(
            "Nominatim could not geocode venue {VenueName} ({ErrorCode}); falling back to Wikidata.",
            venueName,
            primaryResult.Error.Code);

        var fallbackResult = await fallback.GetVenueLocationAsync(
            venueName, street, city, country, cancellationToken);

        if (fallbackResult.IsSuccess)
            return await CacheFoundAsync(cacheKey, fallbackResult, WikidataProvider, venueName, cancellationToken);

        if (fallbackResult.Error.Code == Errors.Geocoding.ProviderRejected.Code)
        {
            logger.LogError(
                "Wikidata rejected the fallback request for venue {VenueName}; returning the Nominatim outcome {PrimaryErrorCode} instead.",
                venueName,
                primaryResult.Error.Code);
            return primaryResult;
        }

        var bothMissed = IsPrimaryMiss(primaryResult.Error) &&
                         fallbackResult.Error.Code == Errors.Geocoding.NotFound.Code;

        // Both providers answering that the address is unknown is an expected outcome (the venue goes to review),
        // not a failure of the system; any other error is.
        logger.Log(
            bothMissed ? LogLevel.Warning : LogLevel.Error,
            "Geocoding failed for venue {VenueName} with both providers: Nominatim {PrimaryErrorCode}, Wikidata {FallbackErrorCode}.",
            venueName,
            primaryResult.Error.Code,
            fallbackResult.Error.Code);

        if (bothMissed)
        {
            await TryCacheAsync(token => cache.SetMissAsync(cacheKey, token), cacheKey, cancellationToken);

            // An area hit says more than "not found": report it whichever provider made it.
            if (primaryResult.Error.Code == Errors.Geocoding.Imprecise.Code)
                return primaryResult;
        }

        return fallbackResult;
    }

    // Only Nominatim can report an area, so only its imprecise result counts as a miss; Wikidata's must be not found.
    private static bool IsPrimaryMiss(Error error) =>
        error.Code == Errors.Geocoding.NotFound.Code || error.Code == Errors.Geocoding.Imprecise.Code;

    private async Task<Result<GeocodedLocation>> CacheFoundAsync(
        string cacheKey,
        Result<GeocodedLocation> result,
        string provider,
        string venueName,
        CancellationToken cancellationToken)
    {
        logger.LogInformation("Venue {VenueName} geocoded by {Provider}.", venueName, provider);

        await TryCacheAsync(
            token => cache.SetFoundAsync(cacheKey, result.Value, provider, token),
            cacheKey,
            cancellationToken);

        return result;
    }

    // A failed cache write must not discard a result that was already paid for with a provider call.
    private async Task TryCacheAsync(
        Func<CancellationToken, Task> write,
        string cacheKey,
        CancellationToken cancellationToken)
    {
        try
        {
            await write(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Failed to cache the geocoding result under {CacheKey}.", cacheKey);
        }
    }
}
