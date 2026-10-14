using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.Fixtures.Application.Common;

/// <summary>
/// Defines stable application-layer error codes for the fixtures bounded context.
/// </summary>
public static class Errors
{
    /// <summary>
    /// Errors related to league create/update command validation and application failures.
    /// </summary>
    public static class League
    {
        /// <summary>
        /// Returned when a create-league request omits the required sport identifier.
        /// </summary>
        public static readonly Error SportIdRequired = new(
            "League.SportIdRequired",
            "Sport id is required.");

        /// <summary>
        /// Returned when an optional sport filter is supplied as an empty identifier.
        /// </summary>
        public static readonly Error InvalidSportId = new(
            "League.InvalidSportId",
            "Sport id must not be empty.");
    }

    /// <summary>
    /// Errors related to season create/update command validation and application failures.
    /// </summary>
    public static class Season
    {
        /// <summary>
        /// Returned when a create-season request omits the required league identifier.
        /// </summary>
        public static readonly Error LeagueIdRequired = new(
            "Season.LeagueIdRequired",
            "League id is required.");
    }

    /// <summary>
    /// Errors related to fixture create command validation.
    /// </summary>
    public static class Fixture
    {
        /// <summary>
        /// Returned when a create-fixture request omits the required sport identifier.
        /// </summary>
        public static readonly Error SportIdRequired = new(
            "Fixture.SportIdRequired",
            "Sport id is required.");

        /// <summary>
        /// Returned when a create-fixture request specifies a season without its league.
        /// </summary>
        public static readonly Error LeagueIdRequiredForSeason = new(
            "Fixture.LeagueIdRequiredForSeason",
            "League id is required when a season is specified.");

        /// <summary>
        /// Returned when a create-fixture request omits the start date.
        /// </summary>
        public static readonly Error StartDateRequired = new(
            "Fixture.StartDateRequired",
            "Start date is required.");

        /// <summary>
        /// Returned when a change-status request specifies an unknown fixture status.
        /// </summary>
        public static readonly Error InvalidStatus = new(
            "Fixture.InvalidStatus",
            "Status is not a known fixture status.");
    }

    /// <summary>
    /// Errors related to admin read endpoint request parameters that cannot be converted into query filters.
    /// </summary>
    public static class AdminFilters
    {
        /// <summary>
        /// Returned when an identifier filter or route parameter is supplied as an empty identifier.
        /// </summary>
        public static readonly Error EmptyId = new(
            "AdminFilters.EmptyId",
            "Identifier must not be empty.");

        /// <summary>
        /// Returned when a fixture status filter contains an unknown status name.
        /// </summary>
        public static readonly Error InvalidFixtureStatus = new(
            "AdminFilters.InvalidFixtureStatus",
            "Status filter contains an unknown fixture status.");

        /// <summary>
        /// Returned when a synchronization state filter contains an unknown state name.
        /// </summary>
        public static readonly Error InvalidSyncState = new(
            "AdminFilters.InvalidSyncState",
            "Synchronization state filter contains an unknown state.");

        /// <summary>
        /// Returned when a geocoding status filter contains an unknown status name.
        /// </summary>
        public static readonly Error InvalidGeocodingStatus = new(
            "AdminFilters.InvalidGeocodingStatus",
            "Geocoding status filter contains an unknown status.");

        /// <summary>
        /// Returned when a provider filter contains a key that is not supported.
        /// </summary>
        public static readonly Error UnknownProvider = new(
            "AdminFilters.UnknownProvider",
            "Provider filter contains an unknown provider key.");
    }

    /// <summary>
    /// Errors related to the administration panel dashboard query.
    /// </summary>
    public static class AdminDashboard
    {
        /// <summary>
        /// Returned when the requested number of recently changed fixtures is outside the allowed range.
        /// </summary>
        public static readonly Error RecentFixturesLimitOutOfRange = new(
            "AdminDashboard.RecentFixturesLimitOutOfRange",
            $"Recent fixtures limit must be between 1 and {MaxRecentFixturesLimit}.");

        /// <summary>
        /// The maximum number of recently changed fixtures that can be requested.
        /// </summary>
        public const int MaxRecentFixturesLimit = 20;
    }

    /// <summary>
    /// Errors related to the admin catalog use cases.
    /// </summary>
    public static class Catalog
    {
        /// <summary>
        /// Returned when cached catalog data is missing and the client must refresh.
        /// </summary>
        public static readonly Error CacheExpired = new(
            "Catalog.CacheExpired",
            "Catalog data expired. Please refresh the page.");

        /// <summary>
        /// Returned when a catalog mutation request is missing required provider identity.
        /// </summary>
        public static readonly Error InvalidRequest = new(
            "Catalog.InvalidRequest",
            "Provider identifier is missing in the request.");

        /// <summary>
        /// Returned when a supplied local id does not match the provider identity in the request.
        /// </summary>
        public static readonly Error IdentityMismatch = new(
            "Catalog.IdentityMismatch",
            "The supplied local identifier does not match the provider identity.");

        /// <summary>
        /// Returned when a catalog item referenced in a mutation is missing from the cached provider catalog.
        /// </summary>
        public static readonly Error ItemNotFoundInCache = new(
            "Catalog.ItemNotFoundInCache",
            "A referenced catalog item was not found in the cached provider catalog.");

        /// <summary>
        /// Returned when a catalog mutation references a provider key that is not supported.
        /// </summary>
        public static readonly Error UnknownProvider = new(
            "Catalog.UnknownProvider",
            "The provider key is not supported.");
    }

    /// <summary>
    /// Errors related to admin command payloads.
    /// </summary>
    public static class AdminCommands
    {
        /// <summary>
        /// Returned when an admin command is sent without its required payload.
        /// </summary>
        public static readonly Error PayloadRequired = new(
            "AdminCommands.PayloadRequired",
            "The request payload is required.");

        /// <summary>
        /// Returned when a required field of an admin request is missing.
        /// </summary>
        public static readonly Error FieldRequired = new(
            "AdminCommands.FieldRequired",
            "The field is required.");

        /// <summary>
        /// Stable code for values longer than their stored column allows.
        /// </summary>
        public const string ValueTooLongCode = "AdminCommands.ValueTooLong";
    }

    /// <summary>
    /// Errors related to venue administration commands.
    /// </summary>
    public static class Venue
    {
        /// <summary>
        /// Returned when a geocoding retry request contains no venue identifiers.
        /// </summary>
        public static readonly Error GeocodingRetryEmpty = new(
            "Venue.GeocodingRetryEmpty",
            "At least one venue identifier must be provided.");

        /// <summary>
        /// Returned when a geocoding retry request contains more venue identifiers than allowed in one call.
        /// </summary>
        public static readonly Error GeocodingRetryTooMany = new(
            "Venue.GeocodingRetryTooMany",
            $"At most {MaxGeocodingRetryVenues} venues can be retried in one request.");

        /// <summary>
        /// The maximum number of venues whose geocoding can be retried in one request.
        /// </summary>
        public const int MaxGeocodingRetryVenues = 100;
    }

    /// <summary>
    /// Errors related to locks that serialize catalog deletion and synchronization.
    /// </summary>
    public static class Locking
    {
        /// <summary>
        /// Returned when a catalog lock cannot be acquired in time because the entry is being synchronized or modified.
        /// </summary>
        public static readonly Error ResourceBusy = new(
            "Locking.ResourceBusy",
            "The resource is being synchronized or modified. Try again shortly.");
    }

    /// <summary>
    /// Errors related to external fixtures provider calls.
    /// </summary>
    public static class ExternalProvider
    {
        /// <summary>
        /// Returned when the provider rejects API credentials.
        /// </summary>
        public static readonly Error Unauthorized = new(
            "ExternalFixtures.Unauthorized",
            "Provider rejected the API credentials.");

        /// <summary>
        /// Returned when the provider rate limit is exceeded.
        /// </summary>
        public static readonly Error RateLimited = new(
            "ExternalFixtures.RateLimited",
            "Provider rate limit was exceeded.");

        /// <summary>
        /// Returned when the provider reports a transient failure.
        /// </summary>
        public static readonly Error Transient = new(
            "ExternalFixtures.Transient",
            "Provider returned a transient failure.");

        /// <summary>
        /// Returned when the provider reports a permanent failure.
        /// </summary>
        public static readonly Error Permanent = new(
            "ExternalFixtures.Permanent",
            "Provider returned a permanent failure.");

        /// <summary>
        /// Returned when the provider payload cannot be parsed or is empty when required.
        /// </summary>
        public static readonly Error InvalidPayload = new(
            "ExternalFixtures.InvalidPayload",
            "Provider returned an invalid payload.");

        /// <summary>
        /// Returned when a long-term sync is requested without an external season identifier.
        /// </summary>
        public static readonly Error MissingSeasonId = new(
            "ExternalFixtures.MissingSeasonId",
            "Long term sync requires ExternalSeasonId.");

        /// <summary>
        /// Returned when no provider client is registered for the provider a league is linked to.
        /// </summary>
        /// <param name="providerKey">The provider key stored on the league.</param>
        public static Error ProviderNotRegistered(string providerKey) => new(
            "ExternalFixtures.ProviderNotRegistered",
            $"No client is registered for provider '{providerKey}'.");
    }

    /// <summary>
    /// Errors related to venue geocoding provider calls.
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
    }
}
