using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Location.Core.Common;
using Sporeo.Location.Core.Geocoding.Abstractions;
using Sporeo.Location.Core.Geocoding.Model;
using Sporeo.Location.Infrastructure.Configuration;
using Errors = Sporeo.Location.Core.Common.Errors;
using System.Globalization;
using System.Net;
using System.Text.Json;

namespace Sporeo.Location.Infrastructure.Providers.Nominatim;

/// <summary>
/// Nominatim-backed geocoding provider.
/// Results are cached by <see cref="FallbackGeocodingDecorator"/>, so this provider always queries Nominatim.
/// The HTTP client's pipeline enforces the Nominatim usage policy (one request at a time, at least one second apart)
/// and waits out a <c>429 Too Many Requests</c> with retries before <c>Geocoding.RateLimited</c> is returned.
/// </summary>
internal sealed class NominatimGeocodingService(
    HttpClient httpClient,
    IOptions<NominatimOptions> options,
    ILogger<NominatimGeocodingService> logger) : IGeocodingService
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

        var requestUri =
            $"search?q={Uri.EscapeDataString(normalizedAddress)}&format=json&limit=5&addressdetails=1";
        if (!string.IsNullOrWhiteSpace(options.Value.Language))
            requestUri += $"&accept-language={Uri.EscapeDataString(options.Value.Language)}";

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
            var results = await JsonSerializer.DeserializeAsync<NominatimResponse[]>(stream, JsonOptions, cancellationToken);
            if (results is null || results.Length == 0)
                return Result.Failure<GeocodedLocation>(Errors.Geocoding.NotFound);

            // The first hit may be an area (city, region, country): take the first one that is a place.
            var location = results.FirstOrDefault(
                candidate => GeocodingPrecisionPolicy.IsPreciseNominatim(candidate.Class, candidate.Type, candidate.AddressType));

            if (location is null)
            {
                logger.LogInformation(
                    "Nominatim located only an area for venue {VenueName} (address type {AddressType}).",
                    venueName,
                    results[0].AddressType);
                return Result.Failure<GeocodedLocation>(Errors.Geocoding.Imprecise);
            }

            if (!double.TryParse(location.Latitude, CultureInfo.InvariantCulture, out var latitude) ||
                !double.TryParse(location.Longitude, CultureInfo.InvariantCulture, out var longitude))
            {
                return Result.Failure<GeocodedLocation>(Errors.Geocoding.ParseError);
            }

            var coordinatesResult = Coordinates.Create(latitude, longitude);
            if (coordinatesResult.IsFailure)
                return Result.Failure<GeocodedLocation>(coordinatesResult.Error);

            GeocodingAddress? domainAddress = null;
            if (location.Address is not null &&
                !string.IsNullOrWhiteSpace(location.Address.Country))
            {
                var resolvedCity = location.Address.City ?? location.Address.Town ?? location.Address.Village;
                var addressResult = GeocodingAddress.Create(
                    location.Address.Road,
                    string.IsNullOrWhiteSpace(resolvedCity) ? null : resolvedCity,
                    location.Address.Country);

                if (addressResult.IsSuccess)
                    domainAddress = addressResult.Value;
            }

            return Result.Success(new GeocodedLocation(coordinatesResult.Value, domainAddress));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Unexpected Nominatim geocoding failure for venue {VenueName}.", venueName);
            return Result.Failure<GeocodedLocation>(
                Errors.Geocoding.UnexpectedFailure);
        }
    }
}
