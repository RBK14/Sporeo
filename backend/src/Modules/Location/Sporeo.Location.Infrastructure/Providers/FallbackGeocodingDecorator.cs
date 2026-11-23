using Microsoft.Extensions.Logging;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Location.Core.Geocoding.Abstractions;
using Sporeo.Location.Core.Geocoding.Model;
using Sporeo.Location.Infrastructure.Caching;
using Sporeo.Location.Infrastructure.Providers.Google;
using Sporeo.Location.Infrastructure.Providers.Nominatim;
using Errors = Sporeo.Location.Core.Common.Errors;

namespace Sporeo.Location.Infrastructure.Providers;

/// <summary>
/// Geocodes venues with Nominatim and falls back to Google when Nominatim cannot locate the venue.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Results of both providers share one cache, keyed by the normalized venue address.</item>
/// <item>A rate-limited Nominatim request is not handed over to Google: it is returned as
/// <c>Geocoding.RateLimited</c> so the message is redelivered once the limit resets.</item>
/// <item>When Google rejects the request because of its configuration (<c>Geocoding.ProviderRejected</c>),
/// the Nominatim outcome is returned instead: a venue Nominatim did not find stays not found rather than being
/// retried against a fallback that cannot answer, and a transient Nominatim error is still retried.</item>
/// <item>A result that only locates an area (<c>Geocoding.Imprecise</c>) is treated like a miss: Nominatim's falls back to
/// Google, and when Google finds nothing precise either, the venue stays unlocated.</item>
/// <item>A miss is cached only when both providers report the venue as not found or imprecise (any combination).
/// It is reported as <c>Geocoding.Imprecise</c> when either provider found only an area. The cached miss stores no
/// type, so a later cache hit reports it as not found; a retry skips the cached miss and asks the providers again.</item>
/// </list>
/// </remarks>
internal sealed class FallbackGeocodingDecorator(
    NominatimGeocodingService primary,
    GoogleGeocodingService fallback,
    GeocodingCache cache,
    ILogger<FallbackGeocodingDecorator> logger) : IGeocodingService
{
    /// <summary>
    /// Provider name recorded for results found by the primary provider, OpenStreetMap Nominatim.
    /// </summary>
    internal const string NominatimProvider = "nominatim";

    /// <summary>
    /// Provider name recorded for results found by the fallback provider, Google Geocoding API.
    /// </summary>
    internal const string GoogleProvider = "google";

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
                "Nominatim is still rate limiting after retries for venue {VenueName}; the request will be redelivered instead of falling back to Google.",
                venueName);
            return primaryResult;
        }

        logger.LogWarning(
            "Nominatim could not geocode venue {VenueName} ({ErrorCode}); falling back to Google.",
            venueName,
            primaryResult.Error.Code);

        var fallbackResult = await fallback.GetVenueLocationAsync(
            venueName, street, city, country, cancellationToken);

        if (fallbackResult.IsSuccess)
            return await CacheFoundAsync(cacheKey, fallbackResult, GoogleProvider, venueName, cancellationToken);

        if (fallbackResult.Error.Code == Errors.Geocoding.ProviderRejected.Code)
        {
            logger.LogError(
                "Google rejected the fallback request for venue {VenueName}; returning the Nominatim outcome {PrimaryErrorCode} instead.",
                venueName,
                primaryResult.Error.Code);
            return primaryResult;
        }

        var bothMissed = IsMiss(primaryResult.Error) && IsMiss(fallbackResult.Error);

        // Both providers answering that the address is unknown is an expected outcome (the venue goes to review),
        // not a failure of the system; any other error is.
        logger.Log(
            bothMissed ? LogLevel.Warning : LogLevel.Error,
            "Geocoding failed for venue {VenueName} with both providers: Nominatim {PrimaryErrorCode}, Google {FallbackErrorCode}.",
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

    private static bool IsMiss(Error error) =>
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
