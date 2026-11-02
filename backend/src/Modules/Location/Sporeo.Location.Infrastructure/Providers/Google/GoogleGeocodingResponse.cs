using System.Text.Json.Serialization;

namespace Sporeo.Location.Infrastructure.Providers.Google;

internal sealed record GoogleGeocodingResponse(
    [property: JsonPropertyName("status")] string? Status,
    [property: JsonPropertyName("error_message")] string? ErrorMessage,
    [property: JsonPropertyName("results")] IReadOnlyList<GoogleGeocodingResult>? Results);

internal sealed record GoogleGeocodingResult(
    [property: JsonPropertyName("geometry")] GoogleGeometry? Geometry,
    [property: JsonPropertyName("address_components")] IReadOnlyList<GoogleAddressComponent>? AddressComponents,
    [property: JsonPropertyName("types")] IReadOnlyList<string>? Types = null);

internal sealed record GoogleGeometry(
    [property: JsonPropertyName("location")] GoogleLatLng? Location);

internal sealed record GoogleLatLng(
    [property: JsonPropertyName("lat")] double? Latitude,
    [property: JsonPropertyName("lng")] double? Longitude);

internal sealed record GoogleAddressComponent(
    [property: JsonPropertyName("long_name")] string? LongName,
    [property: JsonPropertyName("types")] IReadOnlyList<string>? Types);
