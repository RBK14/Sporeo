using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Domain.Common;

/// <summary>
/// Defines stable domain error codes for the fixtures bounded context.
/// </summary>
public static class Errors
{
    /// <summary>
    /// Errors related to <see cref="Fixtures.Fixture"/> aggregates.
    /// </summary>
    public static class Fixture
    {
        /// <summary>
        /// Returned when a fixture name is missing or whitespace.
        /// </summary>
        public static readonly Error EmptyName = new("Fixture.EmptyName", "Fixture name cannot be empty.");

        /// <summary>
        /// Returned when an external provider name is required but missing.
        /// </summary>
        public static readonly Error EmptyProviderName = new("Fixture.EmptyProviderName", "External provider name is required.");

        /// <summary>
        /// Returned when an external provider identifier is required but missing.
        /// </summary>
        public static readonly Error EmptyProviderId = new("Fixture.EmptyProviderId", "External provider ID is required.");

        /// <summary>
        /// Returned when an operation targets a soft-deleted fixture.
        /// </summary>
        public static readonly Error Deleted = new("Fixture.Deleted", "Cannot modify a deleted fixture.");

        /// <summary>
        /// Returned when an operation attempts to modify a finished fixture.
        /// </summary>
        public static readonly Error Finished = new("Fixture.Finished", "Cannot modify a finished fixture.");

        /// <summary>
        /// Returned when external synchronization is attempted on a manually edited fixture.
        /// </summary>
        public static readonly Error LockedForSync = new("Fixture.LockedForSync", "Cannot synchronize a fixture that has been manually edited.");

        /// <summary>
        /// Returned when a fixture status transition is not allowed.
        /// </summary>
        public static readonly Error InvalidStatusTransition = new("Fixture.InvalidStatusTransition", "The requested status transition is not allowed.");

        /// <summary>
        /// Returned when unlocking a cancelled fixture for synchronization, which could never apply provider data again.
        /// </summary>
        public static readonly Error CancelledCannotBeUnlocked = new("Fixture.CancelledCannotBeUnlocked", "A cancelled fixture cannot be returned to synchronization.");

        /// <summary>
        /// Returned when a synchronization operation targets a fixture created manually, without an external provider.
        /// </summary>
        public static readonly Error NotLinkedToProvider = new("Fixture.NotLinkedToProvider", "The fixture is not linked to an external provider, so it cannot be synchronized.");

        /// <summary>
        /// Stable code for fixture-not-found failures.
        /// </summary>
        public const string NotFoundCode = "Fixture.NotFound";

        /// <summary>
        /// Returned when a fixture with the specified identifier cannot be found.
        /// </summary>
        /// <param name="fixtureId">The identifier of the fixture that could not be found.</param>
        public static Error NotFound(FixtureId fixtureId) =>
            new(NotFoundCode, $"Fixture with ID '{fixtureId.Value}' was not found.");
    }

    /// <summary>
    /// Errors related to <see cref="Venues.Venue"/> aggregates.
    /// </summary>
    public static class Venue
    {
        /// <summary>
        /// Returned when a venue name is missing or whitespace.
        /// </summary>
        public static readonly Error EmptyName = new("Venue.EmptyName", "Venue name cannot be empty.");

        /// <summary>
        /// Returned when an external provider name is required but missing.
        /// </summary>
        public static readonly Error EmptyProviderName = new("Venue.EmptyProviderName", "External provider name is required.");

        /// <summary>
        /// Returned when an external provider identifier is required but missing.
        /// </summary>
        public static readonly Error EmptyProviderId = new("Venue.EmptyProviderId", "External provider ID is required.");

        /// <summary>
        /// Returned when an operation targets a soft-deleted venue.
        /// </summary>
        public static readonly Error Deleted = new("Venue.Deleted", "Cannot modify a deleted venue.");

        /// <summary>
        /// Returned when external synchronization is attempted on a manually edited venue.
        /// </summary>
        public static readonly Error LockedForSync = new("Venue.LockedForSync", "Cannot synchronize a venue that has been manually edited.");

        /// <summary>
        /// Returned when a geocoding failure is recorded with a status that is not a failure outcome.
        /// </summary>
        public static readonly Error InvalidGeocodingFailureStatus = new("Venue.InvalidGeocodingFailureStatus", "Geocoding failure status must be NotFound or Failed.");

        /// <summary>
        /// Returned when a synchronization operation targets a venue created manually, without an external provider.
        /// </summary>
        public static readonly Error NotLinkedToProvider = new("Venue.NotLinkedToProvider", "The venue is not linked to an external provider, so it cannot be synchronized.");

        /// <summary>
        /// Stable code for venue-not-found failures.
        /// </summary>
        public const string NotFoundCode = "Venue.NotFound";

        /// <summary>
        /// Returned when a venue with the specified identifier cannot be found.
        /// </summary>
        /// <param name="venueId">The identifier of the venue that could not be found.</param>
        public static Error NotFound(VenueId venueId) =>
            new(NotFoundCode, $"Venue with ID '{venueId.Value}' was not found.");

        /// <summary>
        /// Errors related to venue geographic coordinates.
        /// </summary>
        public static class Coordinates
        {
            /// <summary>
            /// Returned when latitude is outside the valid range of -90 to 90.
            /// </summary>
            public static readonly Error InvalidLatitude = new("Venue.Coordinates.InvalidLatitude", "Latitude must be between -90 and 90.");

            /// <summary>
            /// Returned when longitude is outside the valid range of -180 to 180.
            /// </summary>
            public static readonly Error InvalidLongitude = new("Venue.Coordinates.InvalidLongitude", "Longitude must be between -180 and 180.");
        }

        /// <summary>
        /// Errors related to venue postal addresses.
        /// </summary>
        public static class Address
        {
            /// <summary>
            /// Returned when a provided street value is empty or whitespace.
            /// </summary>
            public static readonly Error EmptyStreet = new("Venue.Address.EmptyStreet", "Street cannot be empty.");

            /// <summary>
            /// Returned when a provided city value is empty or whitespace.
            /// </summary>
            public static readonly Error EmptyCity = new("Venue.Address.EmptyCity", "City cannot be empty or whitespace when provided.");

            /// <summary>
            /// Returned when a provided country value is empty or whitespace.
            /// </summary>
            public static readonly Error EmptyCountry = new("Venue.Address.EmptyCountry", "Country cannot be empty.");
        }
    }

    /// <summary>
    /// Errors related to <see cref="Sports.Sport"/> aggregates.
    /// </summary>
    public static class Sport
    {
        /// <summary>
        /// Returned when a sport name is missing or whitespace.
        /// </summary>
        public static readonly Error EmptyName = new("Sport.EmptyName", "Sport name cannot be empty.");

        /// <summary>
        /// Returned when an operation targets a soft-deleted sport.
        /// </summary>
        public static readonly Error Deleted = new("Sport.Deleted", "Cannot modify a deleted sport.");

        /// <summary>
        /// Stable code for sport-not-found failures.
        /// </summary>
        public const string NotFoundCode = "Sport.NotFound";

        /// <summary>
        /// Returned when a sport with the specified identifier cannot be found.
        /// </summary>
        /// <param name="sportId">The identifier of the sport that could not be found.</param>
        public static Error NotFound(SportId sportId) =>
            new(NotFoundCode, $"Sport with ID '{sportId.Value}' was not found.");
    }

    /// <summary>
    /// Errors related to <see cref="Leagues.League"/> aggregates.
    /// </summary>
    public static class League
    {
        /// <summary>
        /// Returned when a league name is missing or whitespace.
        /// </summary>
        public static readonly Error EmptyName = new("League.EmptyName", "League name cannot be empty.");

        /// <summary>
        /// Returned when an external provider name is required but missing.
        /// </summary>
        public static readonly Error EmptyProviderName = new("League.EmptyProviderName", "External provider name is required.");

        /// <summary>
        /// Returned when an external provider identifier is required but missing.
        /// </summary>
        public static readonly Error EmptyProviderId = new("League.EmptyProviderId", "External provider ID is required.");

        /// <summary>
        /// Returned when an operation targets a soft-deleted league.
        /// </summary>
        public static readonly Error Deleted = new("League.Deleted", "Cannot modify a deleted league.");

        /// <summary>
        /// Returned when external synchronization is attempted on a manually edited league.
        /// </summary>
        public static readonly Error LockedForSync = new("League.LockedForSync", "Cannot synchronize a league that has been manually edited.");

        /// <summary>
        /// Returned when monitoring or synchronization targets a league created manually, without an external provider.
        /// </summary>
        public static readonly Error NotLinkedToProvider = new("League.NotLinkedToProvider", "The league is not linked to an external provider, so it cannot be synchronized.");

        /// <summary>
        /// Stable code for league-not-found failures.
        /// </summary>
        public const string NotFoundCode = "League.NotFound";

        /// <summary>
        /// Returned when a league with the specified identifier cannot be found.
        /// </summary>
        /// <param name="leagueId">The identifier of the league that could not be found.</param>
        public static Error NotFound(LeagueId leagueId) =>
            new(NotFoundCode, $"League with ID '{leagueId.Value}' was not found.");

        /// <summary>
        /// Returned when a league with the specified external identifier cannot be found.
        /// </summary>
        /// <param name="externalLeagueId">The external identifier of the league that could not be found.</param>
        public static Error NotFound(string externalLeagueId) =>
            new(NotFoundCode, $"League with external ID '{externalLeagueId}' was not found.");

        /// <summary>
        /// Returned when a league is associated with a sport that does not match the expected sport.
        /// </summary>
        public static readonly Error InconsistentHierarchy = new("League.InconsistentHierarchy", "The specified League does not belong to the provided Sport.");
    }

    /// <summary>
    /// Errors related to <see cref="Seasons.Season"/> aggregates.
    /// </summary>
    public static class Season
    {
        /// <summary>
        /// Returned when a season name is missing or whitespace.
        /// </summary>
        public static readonly Error EmptyName = new("Season.EmptyName", "Season name cannot be empty.");

        /// <summary>
        /// Returned when an external provider name is required but missing.
        /// </summary>
        public static readonly Error EmptyProviderName = new("Season.EmptyProviderName", "External provider name is required.");

        /// <summary>
        /// Returned when an external provider identifier is required but missing.
        /// </summary>
        public static readonly Error EmptyProviderId = new("Season.EmptyProviderId", "External provider ID is required.");

        /// <summary>
        /// Returned when an operation targets a soft-deleted season.
        /// </summary>
        public static readonly Error Deleted = new("Season.Deleted", "Cannot modify a deleted season.");

        /// <summary>
        /// Returned when external synchronization is attempted on a manually edited season.
        /// </summary>
        public static readonly Error LockedForSync = new("Season.LockedForSync", "Cannot synchronize a season that has been manually edited.");

        /// <summary>
        /// Stable code for season-not-found failures.
        /// </summary>
        public const string NotFoundCode = "Season.NotFound";

        /// <summary>
        /// Returned when a season with the specified identifier cannot be found.
        /// </summary>
        /// <param name="seasonId">The identifier of the season that could not be found.</param>
        public static Error NotFound(SeasonId seasonId) =>
            new(NotFoundCode, $"Season with ID '{seasonId.Value}' was not found.");

        /// <summary>
        /// Returned when a season is associated with a league that does not match the expected league.
        /// </summary>
        public static readonly Error InconsistentHierarchy = new("Season.InconsistentHierarchy", "The specified Season does not belong to the provided League.");
    }
}
