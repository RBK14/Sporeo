using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.Location.Core.Common;

/// <summary>
/// Defines stable error codes for the location bounded context.
/// </summary>
public static class Errors
{
    /// <summary>
    /// Errors related to geographic coordinates.
    /// </summary>
    public static class Coordinates
    {
        /// <summary>
        /// Returned when latitude is outside the valid range of -90 to 90.
        /// </summary>
        public static readonly Error InvalidLatitude = new("Coordinates.InvalidLatitude", "Latitude must be between -90 and 90.");

        /// <summary>
        /// Returned when longitude is outside the valid range of -180 to 180.
        /// </summary>
        public static readonly Error InvalidLongitude = new("Coordinates.InvalidLongitude", "Longitude must be between -180 and 180.");
    }

    /// <summary>
    /// Errors related to geocoded postal addresses.
    /// </summary>
    public static class GeocodingAddress
    {
        /// <summary>
        /// Returned when a provided street value is empty or whitespace.
        /// </summary>
        public static readonly Error EmptyStreet = new("GeocodingAddress.EmptyStreet", "Street cannot be empty.");

        /// <summary>
        /// Returned when a provided city value is empty or whitespace.
        /// </summary>
        public static readonly Error EmptyCity = new("GeocodingAddress.EmptyCity", "City cannot be empty or whitespace when provided.");

        /// <summary>
        /// Returned when a provided country value is empty or whitespace.
        /// </summary>
        public static readonly Error EmptyCountry = new("GeocodingAddress.EmptyCountry", "Country cannot be empty.");
    }

    /// <summary>
    /// Errors related to geocoding provider calls.
    /// </summary>
    public static class Geocoding
    {
        /// <summary>
        /// Returned when the geocoding API cannot be contacted or responds with an unexpected status.
        /// </summary>
        public static readonly Error HttpError = new(
            "Geocoding.HttpError",
            "Failed to contact the geocoding API.");

        /// <summary>
        /// Returned when the geocoding API only locates an area (city, region or country) instead of the venue itself.
        /// </summary>
        public static readonly Error Imprecise = new(
            "Geocoding.Imprecise",
            "The geocoding provider only located the area (city, region or country), not the venue.");

        /// <summary>
        /// Returned when the geocoding API finds no location for the venue.
        /// </summary>
        public static readonly Error NotFound = new(
            "Geocoding.NotFound",
            "Location not found.");

        /// <summary>
        /// Returned when the geocoding API rate limit is exceeded.
        /// </summary>
        public static readonly Error RateLimited = new(
            "Geocoding.RateLimited",
            "Geocoding rate limit was exceeded.");

        /// <summary>
        /// Returned when the geocoding API payload cannot be parsed.
        /// </summary>
        public static readonly Error ParseError = new(
            "Geocoding.ParseError",
            "Failed to parse geocoding API data.");

        /// <summary>
        /// Returned when the geocoding API refuses the request because of its configuration,
        /// for example an invalid API key, disabled billing or an exhausted daily quota.
        /// Retrying does not help until the configuration is fixed.
        /// </summary>
        public static readonly Error ProviderRejected = new(
            "Geocoding.ProviderRejected",
            "The geocoding provider rejected the request; check its configuration.");

        /// <summary>
        /// Returned when processing the geocoding request fails unexpectedly.
        /// </summary>
        public static readonly Error UnexpectedFailure = new(
            "Geocoding.Exception",
            "An unexpected error occurred while processing the geocoding request.");
    }

    /// <summary>
    /// Errors related to location search: city and region suggestions and their details.
    /// </summary>
    public static class Search
    {
        /// <summary>
        /// Maximum length of the text typed by the user.
        /// </summary>
        public const int MaxInputLength = 200;

        /// <summary>
        /// Maximum length of a session token, as required by the provider.
        /// </summary>
        public const int MaxSessionTokenLength = 36;

        /// <summary>
        /// Maximum length of a place identifier.
        /// </summary>
        public const int MaxPlaceIdLength = 256;

        /// <summary>
        /// Returned when the search text is missing or whitespace.
        /// </summary>
        public static readonly Error InputRequired = new("Search.InputRequired", "Search text is required.");

        /// <summary>
        /// Returned when the search text is longer than <see cref="MaxInputLength"/> characters.
        /// </summary>
        public static readonly Error InputTooLong = new(
            "Search.InputTooLong",
            $"Search text must not exceed {MaxInputLength} characters.");

        /// <summary>
        /// Returned when the search session token is missing or whitespace.
        /// </summary>
        public static readonly Error SessionTokenRequired = new("Search.SessionTokenRequired", "Session token is required.");

        /// <summary>
        /// Returned when the session token is too long or contains characters other than letters, digits, '-' and '_'.
        /// </summary>
        public static readonly Error InvalidSessionToken = new(
            "Search.InvalidSessionToken",
            $"Session token must be at most {MaxSessionTokenLength} letters, digits, '-' or '_'.");

        /// <summary>
        /// Returned when the place identifier is missing or whitespace.
        /// </summary>
        public static readonly Error PlaceIdRequired = new("Search.PlaceIdRequired", "Place id is required.");

        /// <summary>
        /// Returned when the place identifier is too long or contains characters other than letters, digits, '-' and '_'.
        /// </summary>
        public static readonly Error InvalidPlaceId = new(
            "Search.InvalidPlaceId",
            $"Place id must be at most {MaxPlaceIdLength} letters, digits, '-' or '_'.");

        /// <summary>
        /// Returned when the language code is not a language tag such as <c>pl</c> or <c>en-GB</c>.
        /// </summary>
        public static readonly Error InvalidLanguageCode = new(
            "Search.InvalidLanguageCode",
            "Language code must be a language tag such as 'pl' or 'en-GB'.");

        /// <summary>
        /// Returned when the provider does not know the requested place.
        /// </summary>
        public static readonly Error PlaceNotFound = new("Search.PlaceNotFound", "Place not found.");

        /// <summary>
        /// Returned when the provider refuses the request as malformed, for example a place id it does not recognize.
        /// </summary>
        public static readonly Error InvalidRequest = new(
            "Search.InvalidRequest",
            "The location search provider rejected the request as invalid.");

        /// <summary>
        /// Returned when the local or provider rate limit is exceeded.
        /// </summary>
        public static readonly Error RateLimited = new("Search.RateLimited", "Location search rate limit was exceeded.");

        /// <summary>
        /// Returned when a single client sends more location search requests than its per-client limit allows.
        /// </summary>
        public static readonly Error TooManyRequests = new(
            "Search.TooManyRequests",
            "Too many location search requests; try again later.");

        /// <summary>
        /// Returned when the provider cannot be contacted, times out or responds with a server error.
        /// </summary>
        public static readonly Error ProviderUnavailable = new(
            "Search.ProviderUnavailable",
            "The location search provider is temporarily unavailable.");

        /// <summary>
        /// Returned when the provider refuses the request because of its configuration,
        /// for example an invalid API key, key restrictions or disabled billing.
        /// Retrying does not help until the configuration is fixed.
        /// </summary>
        public static readonly Error ProviderRejected = new(
            "Search.ProviderRejected",
            "The location search provider rejected the request; check its configuration.");

        /// <summary>
        /// Returned when the provider payload cannot be parsed or lacks required fields.
        /// </summary>
        public static readonly Error ParseError = new(
            "Search.ParseError",
            "Failed to parse location search provider data.");
    }
}
