using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Location.Core.Common;
using Sporeo.Location.Core.Geocoding.Abstractions;
using Sporeo.Location.Core.Geocoding.Model;
using Sporeo.Location.Infrastructure.Configuration;
using Errors = Sporeo.Location.Core.Common.Errors;
using System.Net;
using System.Text.Json;

namespace Sporeo.Location.Infrastructure.Providers.Google;

/// <summary>
/// Google Geocoding API provider, used by <see cref="FallbackGeocodingDecorator"/> when Nominatim cannot locate a venue.
/// The API key is added to each request by the HTTP client's API key handler, never by this class.
/// </summary>
internal sealed class GoogleGeocodingService(
    HttpClient httpClient,
    IOptions<GoogleGeocodingOptions> options,
    ILogger<GoogleGeocodingService> logger) : IGeocodingService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <inheritdoc />
    /// <remarks><paramref name="ignoreCachedMiss"/> has no effect here: the cache is owned by the decorator.</remarks>
    public async Task<Result<GeocodedLocation>> GetVenueLocationAsync(
        string venueName,
        string? street,
        string? city,
        string? country,
        bool ignoreCachedMiss = false,
        CancellationToken cancellationToken = default)
    {
        var normalizedAddress = GeocodingAddressNormalizer.Normalize(venueName, street, city, country);

        var requestUri = $"geocode/json?address={Uri.EscapeDataString(normalizedAddress)}";
        if (!string.IsNullOrWhiteSpace(options.Value.Language))
            requestUri += $"&language={Uri.EscapeDataString(options.Value.Language)}";

        try
        {
            using var response = await httpClient.GetAsync(
                requestUri,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                return Result.Failure<GeocodedLocation>(Errors.Geocoding.RateLimited);

            if (!response.IsSuccessStatusCode)
                return Result.Failure<GeocodedLocation>(Errors.Geocoding.HttpError);

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var payload = await JsonSerializer.DeserializeAsync<GoogleGeocodingResponse>(stream, JsonOptions, cancellationToken);
            if (payload is null)
                return Result.Failure<GeocodedLocation>(Errors.Geocoding.ParseError);

            switch (payload.Status)
            {
                case "OK":
                    var results = payload.Results;
                    if (results is null || results.Count == 0)
                        return Result.Failure<GeocodedLocation>(Errors.Geocoding.NotFound);

                    var result = results.FirstOrDefault(candidate => GeocodingPrecisionPolicy.IsPreciseGoogle(candidate.Types));
                    if (result is null)
                    {
                        logger.LogInformation(
                            "Google located only an area for venue {VenueName} (types {Types}).",
                            venueName,
                            string.Join(',', results[0].Types ?? []));
                        return Result.Failure<GeocodedLocation>(Errors.Geocoding.Imprecise);
                    }

                    return MapResult(result);
                case "ZERO_RESULTS":
                    return Result.Failure<GeocodedLocation>(Errors.Geocoding.NotFound);
                case "OVER_QUERY_LIMIT":
                    logger.LogWarning("Google Geocoding quota exceeded with status {Status}.", payload.Status);
                    return Result.Failure<GeocodedLocation>(Errors.Geocoding.RateLimited);
                // OVER_DAILY_LIMIT also means a missing or invalid key, disabled billing or an exhausted daily cap:
                // none of them is fixed by retrying soon.
                case "REQUEST_DENIED" or "INVALID_REQUEST" or "OVER_DAILY_LIMIT":
                    logger.LogError(
                        "Google Geocoding rejected the request with status {Status}: {ErrorMessage}. Check the API key, its restrictions and billing.",
                        payload.Status,
                        payload.ErrorMessage);
                    return Result.Failure<GeocodedLocation>(Errors.Geocoding.ProviderRejected);
                default:
                    logger.LogWarning(
                        "Google Geocoding returned status {Status}: {ErrorMessage}.",
                        payload.Status,
                        payload.ErrorMessage);
                    return Result.Failure<GeocodedLocation>(Errors.Geocoding.HttpError);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Unexpected Google geocoding failure for venue {VenueName}.", venueName);
            return Result.Failure<GeocodedLocation>(
                Errors.Geocoding.UnexpectedFailure);
        }
    }

    private static Result<GeocodedLocation> MapResult(GoogleGeocodingResult result)
    {
        var location = result.Geometry?.Location;
        if (location?.Latitude is not { } latitude || location.Longitude is not { } longitude)
            return Result.Failure<GeocodedLocation>(Errors.Geocoding.ParseError);

        var coordinatesResult = Coordinates.Create(latitude, longitude);
        if (coordinatesResult.IsFailure)
            return Result.Failure<GeocodedLocation>(coordinatesResult.Error);

        var components = result.AddressComponents ?? [];
        var resolvedCountry = FindComponent(components, "country");

        GeocodingAddress? domainAddress = null;
        if (!string.IsNullOrWhiteSpace(resolvedCountry))
        {
            // Street without the house number, matching the Nominatim "road" field.
            var addressResult = GeocodingAddress.Create(
                FindComponent(components, "route"),
                FindComponent(components, "locality") ?? FindComponent(components, "postal_town"),
                resolvedCountry);

            if (addressResult.IsSuccess)
                domainAddress = addressResult.Value;
        }

        return Result.Success(new GeocodedLocation(coordinatesResult.Value, domainAddress));
    }

    private static string? FindComponent(IReadOnlyList<GoogleAddressComponent> components, string type)
    {
        var value = components
            .FirstOrDefault(component => component.Types?.Contains(type, StringComparer.Ordinal) == true)
            ?.LongName;

        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
}
