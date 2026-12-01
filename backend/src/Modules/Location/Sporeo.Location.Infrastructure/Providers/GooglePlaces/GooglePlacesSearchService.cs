// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Location.Core.Common;
using Sporeo.Location.Core.Search.Abstractions;
using Sporeo.Location.Core.Search.Model;
using Sporeo.Location.Infrastructure.Configuration;
using Errors = Sporeo.Location.Core.Common.Errors;

namespace Sporeo.Location.Infrastructure.Providers.GooglePlaces;

/// <summary>
/// Google Places API (New) provider for location search, limited to cities and regions.
/// The session token is passed through unchanged, so Google bills the autocomplete requests and the closing
/// Place Details request of one search as a single session.
/// The API key is added to each request by the HTTP client's API key handler, never by this class.
/// </summary>
internal sealed class GooglePlacesSearchService(
    HttpClient httpClient,
    IOptions<GooglePlacesOptions> options,
    ILogger<GooglePlacesSearchService> logger) : ISearchService
{
    internal const string FieldMaskHeader = "X-Goog-FieldMask";

    internal const string AutocompleteFieldMask =
        "suggestions.placePrediction.placeId," +
        "suggestions.placePrediction.text.text," +
        "suggestions.placePrediction.structuredFormat";

    // Essentials fields only: the cheapest Place Details SKU. The display name is already in the suggestion.
    internal const string PlaceDetailsFieldMask = "id,formattedAddress,location";

    // A bare "places:autocomplete" would parse as an absolute URI with the "places" scheme.
    private static readonly Uri AutocompleteUri = new("./places:autocomplete", UriKind.Relative);

    // "(regions)" covers cities, postal codes, administrative areas and countries.
    private static readonly string[] IncludedPrimaryTypes = ["(regions)"];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<PlaceSuggestion>>> AutocompleteAsync(
        string input,
        string sessionToken,
        string? languageCode,
        CancellationToken cancellationToken = default)
    {
        var body = new GooglePlacesAutocompleteRequest(
            input,
            sessionToken,
            ResolveLanguageCode(languageCode),
            IncludedPrimaryTypes);

        using var request = new HttpRequestMessage(HttpMethod.Post, AutocompleteUri)
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.Add(FieldMaskHeader, AutocompleteFieldMask);

        // The input is validated before it gets here, so a 400 means our own request or configuration is wrong,
        // for example an unsupported region or language code, not that the client sent something invalid.
        return await SendAsync<GooglePlacesAutocompleteResponse, IReadOnlyList<PlaceSuggestion>>(
            request,
            "autocomplete",
            Errors.Search.ProviderRejected,
            MapSuggestions,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<PlaceDetails>> GetPlaceDetailsAsync(
        string placeId,
        string sessionToken,
        string? languageCode,
        CancellationToken cancellationToken = default)
    {
        var requestUri = $"places/{Uri.EscapeDataString(placeId)}" +
            $"?sessionToken={Uri.EscapeDataString(sessionToken)}" +
            $"&languageCode={Uri.EscapeDataString(ResolveLanguageCode(languageCode))}";

        using var request = new HttpRequestMessage(HttpMethod.Get, requestUri);
        request.Headers.Add(FieldMaskHeader, PlaceDetailsFieldMask);

        // A 400 here usually means a place id Google does not accept, which the client sent.
        return await SendAsync<GooglePlaceResponse, PlaceDetails>(
            request,
            "place details",
            Errors.Search.InvalidRequest,
            payload => MapPlaceDetails(payload, placeId),
            cancellationToken);
    }

    private string ResolveLanguageCode(string? languageCode) =>
        string.IsNullOrWhiteSpace(languageCode) ? options.Value.DefaultLanguageCode : languageCode;

    private async Task<Result<TValue>> SendAsync<TPayload, TValue>(
        HttpRequestMessage request,
        string operation,
        Error badRequestError,
        Func<TPayload, Result<TValue>> map,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
                return Result.Failure<TValue>(
                    await MapFailureAsync(response, operation, badRequestError, cancellationToken));

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var payload = await JsonSerializer.DeserializeAsync<TPayload>(stream, JsonOptions, cancellationToken);

            return payload is null
                ? Result.Failure<TValue>(Errors.Search.ParseError)
                : map(payload);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Google Places {Operation} returned a payload that could not be parsed.", operation);
            return Result.Failure<TValue>(Errors.Search.ParseError);
        }
        catch (Exception ex)
        {
            // Connection failures, Polly timeouts and an open circuit all mean Google cannot be reached right now.
            logger.LogWarning(ex, "Google Places {Operation} request failed.", operation);
            return Result.Failure<TValue>(Errors.Search.ProviderUnavailable);
        }
    }

    private async Task<Error> MapFailureAsync(
        HttpResponseMessage response,
        string operation,
        Error badRequestError,
        CancellationToken cancellationToken)
    {
        switch (response.StatusCode)
        {
            case HttpStatusCode.NotFound:
                return Errors.Search.PlaceNotFound;
            case HttpStatusCode.TooManyRequests:
                logger.LogWarning("Google Places {Operation} was rate limited.", operation);
                return Errors.Search.RateLimited;
            case HttpStatusCode.BadRequest:
                var invalid = await ReadErrorAsync(response, cancellationToken);
                logger.Log(
                    badRequestError == Errors.Search.InvalidRequest ? LogLevel.Warning : LogLevel.Error,
                    "Google Places {Operation} rejected the request as invalid with status {Status}: {ErrorMessage}.",
                    operation,
                    invalid?.Status,
                    invalid?.Message);
                return badRequestError;
            case HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden:
                var rejected = await ReadErrorAsync(response, cancellationToken);
                logger.LogError(
                    "Google Places {Operation} rejected the request with status {Status}: {ErrorMessage}. Check the API key, its restrictions and billing.",
                    operation,
                    rejected?.Status,
                    rejected?.Message);
                return Errors.Search.ProviderRejected;
            default:
                logger.LogWarning(
                    "Google Places {Operation} responded with HTTP {StatusCode}.",
                    operation,
                    (int)response.StatusCode);
                return Errors.Search.ProviderUnavailable;
        }
    }

    private static async Task<GooglePlacesError?> ReadErrorAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            var payload = await response.Content.ReadFromJsonAsync<GooglePlacesErrorResponse>(JsonOptions, cancellationToken);
            return payload?.Error;
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            return null;
        }
    }

    private static Result<IReadOnlyList<PlaceSuggestion>> MapSuggestions(GooglePlacesAutocompleteResponse payload)
    {
        // Google omits "suggestions" entirely when nothing matches.
        IReadOnlyList<PlaceSuggestion> suggestions = (payload.Suggestions ?? [])
            .Select(suggestion => suggestion.PlacePrediction)
            .Where(prediction => !string.IsNullOrWhiteSpace(prediction?.PlaceId) &&
                                 !string.IsNullOrWhiteSpace(prediction.Text?.Text))
            .Select(prediction => new PlaceSuggestion(
                prediction!.PlaceId!,
                prediction.Text!.Text!,
                NullIfWhiteSpace(prediction.StructuredFormat?.MainText?.Text) ?? prediction.Text.Text!,
                NullIfWhiteSpace(prediction.StructuredFormat?.SecondaryText?.Text)))
            .ToList();

        return Result.Success(suggestions);
    }

    private static Result<PlaceDetails> MapPlaceDetails(GooglePlaceResponse payload, string requestedPlaceId)
    {
        if (payload.Location?.Latitude is not { } latitude || payload.Location.Longitude is not { } longitude)
            return Result.Failure<PlaceDetails>(Errors.Search.ParseError);

        var coordinatesResult = Coordinates.Create(latitude, longitude);
        if (coordinatesResult.IsFailure)
            return Result.Failure<PlaceDetails>(Errors.Search.ParseError);

        return Result.Success(new PlaceDetails(
            NullIfWhiteSpace(payload.Id) ?? requestedPlaceId,
            NullIfWhiteSpace(payload.FormattedAddress),
            coordinatesResult.Value));
    }

    private static string? NullIfWhiteSpace(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;
}
