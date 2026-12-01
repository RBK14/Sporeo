// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Location.Core.Common;
using Sporeo.Location.Core.Geocoding.Model;
using Sporeo.Location.Infrastructure.Configuration;
using Errors = Sporeo.Location.Core.Common.Errors;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Sporeo.Location.Infrastructure.Providers.Wikidata;

/// <summary>
/// Wikidata (CC0) provider, used by <see cref="FallbackGeocodingDecorator"/> when Nominatim cannot locate a venue.
/// It searches for items with a coordinate location (<c>P625</c>) named like the venue and takes the first one that is
/// a sports venue, by its type (<c>P31</c>) or by a venue word in its label or description in the configured languages.
/// The HTTP client's pipeline sends one request at a time, at least one second apart, with the identifying
/// User-Agent the Wikimedia User-Agent policy requires.
/// </summary>
/// <remarks>
/// A hit gives coordinates only, never an address: the address the fixture provider gave for the venue stays as it is.
/// There is no imprecise outcome: a sports venue item with a coordinate location is a point.
/// </remarks>
internal sealed class WikidataGeocodingService(
    HttpClient httpClient,
    IOptions<WikidataOptions> options,
    ILogger<WikidataGeocodingService> logger)
{
    private const int SearchLimit = 5;
    private const string CoordinateLocationProperty = "P625";
    private const string InstanceOfProperty = "P31";

    private static readonly TimeSpan KeywordMatchTimeout = TimeSpan.FromMilliseconds(100);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Locates the venue with Wikidata. The cache is owned by <see cref="FallbackGeocodingDecorator"/>.
    /// The street and country are not used: Wikidata items are found by name, and both only add noise to the search.
    /// </summary>
    public async Task<Result<GeocodedLocation>> GetVenueLocationAsync(
        string venueName,
        string? street,
        string? city,
        string? country,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // The name with the city first tells apart venues of the same name; the name alone finds items whose
            // label or search text does not mention the city. The first query that yields a venue wins.
            foreach (var query in CreateQueries(venueName, city))
            {
                var searchResult = await SearchAsync(query, venueName, cancellationToken);
                if (searchResult.IsFailure)
                    return Result.Failure<GeocodedLocation>(searchResult.Error);

                var itemIds = searchResult.Value;
                if (itemIds.Count == 0)
                    continue;

                var entitiesResult = await GetEntitiesAsync(itemIds, venueName, cancellationToken);
                if (entitiesResult.IsFailure)
                    return Result.Failure<GeocodedLocation>(entitiesResult.Error);

                var venue = PickVenue(itemIds, entitiesResult.Value);
                if (venue is null)
                    continue;

                logger.LogInformation(
                    "Wikidata matched venue {VenueName} to item {ItemId}.",
                    venueName,
                    venue.Value.ItemId);

                return MapCoordinates(venue.Value.Coordinate);
            }

            logger.LogInformation("Wikidata found no venue item for venue {VenueName}.", venueName);
            return Result.Failure<GeocodedLocation>(Errors.Geocoding.NotFound);
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Wikidata returned an invalid payload for venue {VenueName}.", venueName);
            return Result.Failure<GeocodedLocation>(Errors.Geocoding.ParseError);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Unexpected Wikidata geocoding failure for venue {VenueName}.", venueName);
            return Result.Failure<GeocodedLocation>(
                Errors.Geocoding.UnexpectedFailure);
        }
    }

    private static IEnumerable<string> CreateQueries(string venueName, string? city)
    {
        var name = venueName.Trim();

        if (!string.IsNullOrWhiteSpace(city))
            yield return $"{name} {city.Trim()}";

        yield return name;
    }

    private async Task<Result<IReadOnlyList<string>>> SearchAsync(
        string query,
        string venueName,
        CancellationToken cancellationToken)
    {
        // haswbstatement:P625 keeps only items with a coordinate location, so every hit can be placed on the map.
        var search = Uri.EscapeDataString($"{query} haswbstatement:{CoordinateLocationProperty}");
        var requestUri = $"api.php?action=query&list=search&srsearch={search}&srlimit={SearchLimit}&format=json";

        var result = await GetAsync<WikidataSearchResponse>(requestUri, payload => payload.Error, venueName, cancellationToken);
        if (result.IsFailure)
            return Result.Failure<IReadOnlyList<string>>(result.Error);

        IReadOnlyList<string> itemIds = (result.Value.Query?.Search ?? [])
            .Select(hit => hit.Title)
            .OfType<string>()
            .Where(title => !string.IsNullOrWhiteSpace(title))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        return Result.Success(itemIds);
    }

    private async Task<Result<IReadOnlyDictionary<string, WikidataEntity>>> GetEntitiesAsync(
        IReadOnlyList<string> itemIds,
        string venueName,
        CancellationToken cancellationToken)
    {
        var ids = Uri.EscapeDataString(string.Join('|', itemIds));
        var props = Uri.EscapeDataString("labels|descriptions|claims");
        var languages = Uri.EscapeDataString(string.Join('|', options.Value.EffectiveLanguages));
        var requestUri = $"api.php?action=wbgetentities&ids={ids}&props={props}&languages={languages}&format=json";

        var result = await GetAsync<WikidataEntitiesResponse>(requestUri, payload => payload.Error, venueName, cancellationToken);
        if (result.IsFailure)
            return Result.Failure<IReadOnlyDictionary<string, WikidataEntity>>(result.Error);

        return Result.Success(result.Value.Entities ?? new Dictionary<string, WikidataEntity>());
    }

    // Sends one API request and maps the HTTP status and the MediaWiki error object to geocoding errors.
    // Only the venue name is logged: the URL holds the search text, which telemetry redacts as well.
    private async Task<Result<TResponse>> GetAsync<TResponse>(
        string requestUri,
        Func<TResponse, WikidataApiError?> getError,
        string venueName,
        CancellationToken cancellationToken)
        where TResponse : class
    {
        using var response = await httpClient.GetAsync(
            requestUri,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.TooManyRequests)
            return Result.Failure<TResponse>(Errors.Geocoding.RateLimited);

        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            logger.LogError(
                "Wikidata rejected the request for venue {VenueName} with 403 Forbidden. Check the User-Agent: the Wikimedia User-Agent policy requires it to identify the client and name a contact.",
                venueName);
            return Result.Failure<TResponse>(Errors.Geocoding.ProviderRejected);
        }

        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning(
                "Wikidata answered the request for venue {VenueName} with HTTP {StatusCode}.",
                venueName,
                (int)response.StatusCode);
            return Result.Failure<TResponse>(Errors.Geocoding.HttpError);
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var payload = await JsonSerializer.DeserializeAsync<TResponse>(stream, JsonOptions, cancellationToken);
        if (payload is null)
            return Result.Failure<TResponse>(Errors.Geocoding.ParseError);

        if (getError(payload) is { } error)
        {
            // MediaWiki reports its own limits in the body, often with HTTP 200: wait them out like a 429.
            if (error.Code is "ratelimited" or "maxlag")
            {
                logger.LogWarning(
                    "Wikidata limited the request for venue {VenueName} with error {ErrorCode}.",
                    venueName,
                    error.Code);
                return Result.Failure<TResponse>(Errors.Geocoding.RateLimited);
            }

            logger.LogWarning(
                "Wikidata returned error {ErrorCode} for venue {VenueName}: {ErrorInfo}.",
                error.Code,
                venueName,
                error.Info);
            return Result.Failure<TResponse>(Errors.Geocoding.HttpError);
        }

        return Result.Success(payload);
    }

    // The first item, in search order, that has a coordinate location and is a venue.
    private (string ItemId, JsonElement Coordinate)? PickVenue(
        IReadOnlyList<string> itemIds,
        IReadOnlyDictionary<string, WikidataEntity> entities)
    {
        var venueTypes = options.Value.EffectiveVenueTypes;
        var venueKeywords = options.Value.EffectiveVenueKeywords;

        foreach (var itemId in itemIds)
        {
            if (!entities.TryGetValue(itemId, out var entity))
                continue;

            var coordinate = GetClaimValues(entity, CoordinateLocationProperty).FirstOrDefault();
            if (coordinate.ValueKind != JsonValueKind.Object)
                continue;

            var isVenueType = GetClaimValues(entity, InstanceOfProperty)
                .Select(GetItemId)
                .Any(type => type is not null && venueTypes.Contains(type, StringComparer.Ordinal));

            if (isVenueType || HasVenueKeyword(entity, venueKeywords))
                return (itemId, coordinate);
        }

        return null;
    }

    // Values of the property's claims in claim order; a claim without a value (somevalue, novalue) yields an
    // undefined element, so the first claim decides even when it has no value.
    private static IEnumerable<JsonElement> GetClaimValues(WikidataEntity entity, string property) =>
        (entity.Claims?.GetValueOrDefault(property) ?? [])
        .Select(claim => claim.MainSnak?.DataValue?.Value ?? default);

    private static string? GetItemId(JsonElement value) =>
        value.ValueKind == JsonValueKind.Object &&
        value.TryGetProperty("id", out var id) &&
        id.ValueKind == JsonValueKind.String
            ? id.GetString()
            : null;

    // A keyword at the start of a word of the labels and descriptions: it also catches venues typed more specifically
    // than the configured venue types, for example a racing circuit or a cricket ground. Only the start of the word is
    // anchored, so inflected forms ("stadionu") match, while a keyword inside a word ("Sheffield") does not.
    // The text holds every label and description the entity came with, which are those of the requested languages
    // only, so a Polish-only item (a small "Stadion Miejski w ..." with just a pl label) is matched through its
    // Polish label.
    private static bool HasVenueKeyword(WikidataEntity entity, IReadOnlyList<string> venueKeywords)
    {
        var texts = (entity.Labels?.Values.Select(label => label.Value) ?? [])
            .Concat(entity.Descriptions?.Values.Select(description => description.Value) ?? []);
        var text = string.Join(' ', texts.Where(value => !string.IsNullOrWhiteSpace(value)));

        return venueKeywords.Any(keyword =>
            !string.IsNullOrWhiteSpace(keyword) &&
            Regex.IsMatch(
                text,
                $@"\b{Regex.Escape(keyword.Trim())}",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
                KeywordMatchTimeout));
    }

    private static Result<GeocodedLocation> MapCoordinates(JsonElement coordinate)
    {
        if (!TryGetDouble(coordinate, "latitude", out var latitude) ||
            !TryGetDouble(coordinate, "longitude", out var longitude))
        {
            return Result.Failure<GeocodedLocation>(Errors.Geocoding.ParseError);
        }

        var coordinatesResult = Coordinates.Create(latitude, longitude);
        if (coordinatesResult.IsFailure)
            return Result.Failure<GeocodedLocation>(coordinatesResult.Error);

        // No address: the venue keeps the address the fixture provider gave for it.
        return Result.Success(new GeocodedLocation(coordinatesResult.Value, null));
    }

    private static bool TryGetDouble(JsonElement element, string propertyName, out double value)
    {
        value = 0;
        return element.TryGetProperty(propertyName, out var property) &&
               property.ValueKind == JsonValueKind.Number &&
               property.TryGetDouble(out value);
    }
}
