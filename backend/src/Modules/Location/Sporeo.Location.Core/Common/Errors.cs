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
    }
}
