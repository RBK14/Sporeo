using System.Text.Json.Serialization;

namespace Sporeo.Location.Infrastructure.Providers.GooglePlaces;

internal sealed record GooglePlacesAutocompleteRequest(
    [property: JsonPropertyName("input")] string Input,
    [property: JsonPropertyName("sessionToken")] string SessionToken,
    [property: JsonPropertyName("languageCode")] string LanguageCode,
    [property: JsonPropertyName("includedPrimaryTypes")] IReadOnlyList<string> IncludedPrimaryTypes,
    [property: JsonPropertyName("includedRegionCodes"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<string>? IncludedRegionCodes);

internal sealed record GooglePlacesAutocompleteResponse(
    [property: JsonPropertyName("suggestions")] IReadOnlyList<GooglePlacesSuggestion>? Suggestions);

internal sealed record GooglePlacesSuggestion(
    [property: JsonPropertyName("placePrediction")] GooglePlacePrediction? PlacePrediction);

internal sealed record GooglePlacePrediction(
    [property: JsonPropertyName("placeId")] string? PlaceId,
    [property: JsonPropertyName("text")] GoogleFormattableText? Text,
    [property: JsonPropertyName("structuredFormat")] GoogleStructuredFormat? StructuredFormat);

internal sealed record GoogleStructuredFormat(
    [property: JsonPropertyName("mainText")] GoogleFormattableText? MainText,
    [property: JsonPropertyName("secondaryText")] GoogleFormattableText? SecondaryText);

internal sealed record GoogleFormattableText(
    [property: JsonPropertyName("text")] string? Text);

internal sealed record GooglePlaceResponse(
    [property: JsonPropertyName("id")] string? Id,
    [property: JsonPropertyName("formattedAddress")] string? FormattedAddress,
    [property: JsonPropertyName("location")] GooglePlaceLocation? Location);

internal sealed record GooglePlaceLocation(
    [property: JsonPropertyName("latitude")] double? Latitude,
    [property: JsonPropertyName("longitude")] double? Longitude);

internal sealed record GooglePlacesErrorResponse(
    [property: JsonPropertyName("error")] GooglePlacesError? Error);

internal sealed record GooglePlacesError(
    [property: JsonPropertyName("status")] string? Status,
    [property: JsonPropertyName("message")] string? Message);
