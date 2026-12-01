// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ErrorCodeMessages } from '@/shared/i18n/errorMessage'

// Keyed like the API error codes: Sport.NotFound is codes.Sport.NotFound (see getErrorMessage). Checked
// against the union of the codes, so a code without a message does not compile.
const codes = {
  Account: {
    DisplayNameRequired: 'The display name is required.',
    EmailRequired: 'The e-mail address is required.',
    EmailTaken: 'An account with this e-mail address already exists.',
    EmailTooLong: 'The e-mail address must not exceed 256 characters.',
    IncorrectPassword: 'The password is incorrect.',
    InvalidConfirmationToken: 'The confirmation link is invalid or has expired. Ask for a new one.',
    InvalidDisplayNameLength: 'The display name must be between 2 and 50 characters long.',
    InvalidEmail: 'The e-mail address is invalid.',
    InvalidPassword: 'At least 8 characters, including a digit, a lowercase and an uppercase letter.',
    InvalidResetToken: 'The password reset link is invalid or has expired. Ask for a new one.',
    LastAdministrator:
      'The last administrator cannot lose the role or be deleted. Grant the role to another account first.',
    NotFound: 'No account uses this e-mail address.',
    PasswordRequired: 'The password is required.',
    TokenRequired: 'The link is incomplete. Ask for a new one.',
    UserIdRequired: 'The link is incomplete. Ask for a new one.',
  },
  AdminCommands: {
    FieldRequired: 'This field is required.',
    PayloadRequired: 'The request is empty.',
    ValueTooLong: 'The value is too long.',
  },
  AdminDashboard: {
    RecentFixturesLimitOutOfRange: 'The number of recent fixtures must be between 1 and 20.',
  },
  AdminFilters: {
    EmptyId: 'A filter contains an empty identifier.',
    InvalidFixtureStatus: 'The status filter contains an unknown fixture status.',
    InvalidGeocodingStatus: 'The geocoding filter contains an unknown status.',
    InvalidSyncState: 'The synchronization filter contains an unknown state.',
    UnknownProvider: 'The provider filter contains an unknown provider.',
  },
  AdminFixtureFilters: {
    InvalidDateRange: 'The start date must not be after the end date.',
    InvalidStatus: 'The status filter contains an unknown fixture status.',
    InvalidSyncState: 'The synchronization filter contains an unknown state.',
    ProviderIdTooLong: 'The provider ID is too long.',
    ProviderKeyRequired: 'Choose a provider to search by its ID.',
    Required: 'The filters are missing.',
    SearchTermTooLong: 'The search text is too long.',
  },
  AdminLeagueFilters: {
    Required: 'The filters are missing.',
    SearchTermTooLong: 'The search text is too long.',
  },
  AdminSportFilters: {
    Required: 'The filters are missing.',
    SearchTermTooLong: 'The search text is too long.',
  },
  AdminVenueFilters: {
    CityTooLong: 'The city is too long.',
    CountryTooLong: 'The country is too long.',
    InvalidGeocodingStatus: 'The geocoding filter contains an unknown status.',
    Required: 'The filters are missing.',
    SearchTermTooLong: 'The search text is too long.',
  },
  Auth: {
    Forbidden: 'You do not have permission for this operation.',
    Unauthorized: 'The session has expired. Sign in again.',
  },
  Catalog: {
    IdentityMismatch: 'The catalog has changed meanwhile and has been reloaded. Review the changes and save again.',
    InvalidRequest: 'A provider identifier is missing in the changes.',
    ItemNotFoundInCache: 'A changed item is no longer in the provider catalog. The catalog has been reloaded.',
    Unavailable: 'The provider catalog is still loading. Try again in a moment.',
    UnknownProvider: 'The provider is not supported.',
  },
  Error: {
    NullValue: 'A required value is missing.',
    ValidationFailure: 'Some values were rejected. Check them and try again.',
  },
  ExternalFixtures: {
    InvalidPayload: 'The provider returned invalid data.',
    MissingSeasonId: 'The season has no ID at the provider.',
    Permanent: 'The provider refused the request.',
    ProviderNotRegistered: 'The provider is not configured.',
    RateLimited: 'The request limit of the provider has been reached. Try again later.',
    Transient: 'The provider failed to answer. Try again shortly.',
    Unauthorized: 'The provider rejected the API credentials.',
    Unavailable: 'The provider is temporarily unavailable.',
  },
  ExternalProvider: {
    EmptyProviderId: 'The provider ID is required.',
    InvalidKey: 'The provider key is invalid.',
    ProviderIdTooLong: 'The provider ID must be at most 100 characters.',
  },
  Fixture: {
    CancelledCannotBeUnlocked: 'A cancelled fixture cannot return to synchronization.',
    Deleted: 'The fixture has been deleted meanwhile.',
    EmptyName: 'Enter a name.',
    Finished: 'The fixture has finished and can no longer be changed.',
    InvalidStatus: 'The status is unknown.',
    InvalidStatusTransition: 'The fixture cannot change to this status.',
    LeagueIdRequiredForSeason: 'Choose a league for the season.',
    LockedForSync: 'The fixture has been edited manually, so it is not synchronized.',
    NotFound: 'The fixture no longer exists.',
    NotLinkedToProvider: 'The fixture is not linked to a provider, so it cannot be synchronized.',
    SportIdRequired: 'Choose a sport.',
    StartDateRequired: 'Enter the start date.',
  },
  FixtureFilters: {
    InvalidDateRange: 'The start date must not be after the end date.',
    Required: 'The filters are missing.',
  },
  Gateway: {
    BadGateway: 'The service could not be reached. Try again shortly.',
    PayloadTooLarge: 'The request is too large.',
    RouteNotFound: 'This operation is not available.',
    ServiceUnavailable: 'The service is temporarily unavailable. Try again shortly.',
    Timeout: 'The service did not answer in time. Try again.',
  },
  League: {
    Deleted: 'The league has been deleted meanwhile.',
    EmptyName: 'Enter a name.',
    InconsistentHierarchy: 'The league does not belong to the chosen sport.',
    InvalidSportId: 'Choose a sport.',
    NotFound: 'The league no longer exists.',
    NotLinkedToProvider: 'The league is not linked to a provider, so it cannot be synchronized.',
    SportIdRequired: 'Choose a sport.',
  },
  Locking: {
    ResourceBusy: 'The record is being updated right now (e.g. by synchronization). Try again shortly.',
  },
  NearbyFixtures: {
    InvalidRadius: 'The radius must be greater than zero.',
    RadiusTooLarge: 'The radius must not exceed 100 km.',
  },
  Pagination: {
    InvalidPageNumber: 'The page number is invalid.',
    InvalidPageSize: 'The page size must be between 1 and 100.',
    Required: 'The pagination is missing.',
  },
  Profile: {
    DisplayNameRequired: 'The display name is required.',
    InvalidDisplayNameLength: 'The display name must be between 2 and 50 characters long.',
    NotFound: 'The profile does not exist yet. It is created shortly after sign-up.',
  },
  RateLimit: {
    Exceeded: 'Too many requests. Try again later.',
  },
  RateLimiting: {
    TooManyRequests: 'Too many attempts. Try again later.',
  },
  Request: {
    Invalid: 'The request is invalid.',
    MethodNotAllowed: 'This operation is not available.',
    NotFound: 'The record no longer exists.',
    TooLarge: 'The request is too large.',
    TooManyRequests: 'Too many requests. Try again later.',
    UnsupportedMediaType: 'The request format is not supported.',
  },
  Search: {
    InputRequired: 'Type a place to search for.',
    InputTooLong: 'The search text is too long.',
    InvalidLanguageCode: 'The language of the search is not supported.',
    InvalidPlaceId: 'This place is no longer available. Search for it again.',
    InvalidRequest: 'The search could not be sent. Try again.',
    InvalidSessionToken: 'The search has expired. Search again.',
    ParseError: 'Search is temporarily unavailable.',
    PlaceIdRequired: 'Choose a place from the list.',
    PlaceNotFound: 'This place is no longer available. Search for it again.',
    ProviderRejected: 'Search is temporarily unavailable.',
    ProviderUnavailable: 'Search is temporarily unavailable.',
    RateLimited: 'Search is temporarily unavailable.',
    SessionTokenRequired: 'The search has expired. Search again.',
    TooManyRequests: 'Too many searches. Try again in a moment.',
  },
  Season: {
    Deleted: 'The season has been deleted meanwhile.',
    EmptyName: 'Enter a name.',
    InconsistentHierarchy: 'The season does not belong to the chosen league.',
    LeagueIdRequired: 'Choose a league.',
    NotFound: 'The season no longer exists.',
  },
  Server: {
    Unexpected: 'An unexpected error occurred. Try again.',
  },
  SignIn: {
    EmailNotConfirmed: 'Confirm your e-mail address before signing in.',
    InvalidCredentials: 'Incorrect e-mail address or password.',
    LockedOut: 'The account is temporarily locked after too many failed attempts. Try again later.',
    SessionExpired: 'The session has expired. Sign in again.',
  },
  Sport: {
    Deleted: 'The sport has been deleted meanwhile.',
    EmptyName: 'Enter a name.',
    NotFound: 'The sport no longer exists.',
  },
  SyncFixtures: {
    BatchTooLarge: 'Too many fixtures in one batch.',
    FixturesEmpty: 'No fixtures to synchronize.',
    FixturesRequired: 'No fixtures to synchronize.',
  },
  Venue: {
    Address: {
      EmptyCity: 'Enter the city or leave it empty.',
      EmptyCountry: 'Enter the country.',
      EmptyStreet: 'Enter the street.',
    },
    Coordinates: {
      InvalidLatitude: 'The latitude must be between -90 and 90.',
      InvalidLongitude: 'The longitude must be between -180 and 180.',
    },
    Deleted: 'The venue has been deleted meanwhile.',
    EmptyName: 'Enter a name.',
    GeocodingRetryEmpty: 'Choose at least one venue.',
    GeocodingRetryTooMany: 'At most 100 venues can be located again at once.',
    InvalidGeocodingFailureStatus: 'The geocoding status is invalid.',
    LockedForSync: 'The venue has been edited manually, so it is not synchronized.',
    NotFound: 'The venue no longer exists.',
    NotLinkedToProvider: 'The venue is not linked to a provider, so it cannot be synchronized.',
    ProviderMismatch: 'The venue is linked to a different provider.',
  },
} as const satisfies ErrorCodeMessages

export default {
  codes,
  // The fallback for a code without a message and for errors without a code (e.g. no connection).
  kinds: {
    network: 'No connection to the server. Check your connection and try again.',
    timeout: 'The server did not answer in time. Try again.',
    validation: 'Some values were rejected. Check them and try again.',
    unauthorized: 'The session has expired. Sign in again.',
    forbidden: 'You do not have permission for this operation.',
    notFound: 'The record no longer exists. It may have been deleted meanwhile.',
    conflict: 'The data has changed meanwhile. Review it and try again.',
    rateLimited: 'Too many attempts. Try again later.',
    unavailable: 'The service is temporarily unavailable. Try again shortly.',
    server: 'An unexpected server error occurred. Try again.',
    unknown: 'Something went wrong. Try again.',
  },
  // ErrorState: what a screen shows in place of the data it could not load (see errorStateOf).
  states: {
    network: { title: 'No internet connection', body: 'Check your connection and try again.' },
    timeout: { title: 'The server is not responding', body: 'It is taking too long. Try again in a moment.' },
    unavailable: { title: 'Service temporarily unavailable', body: "We're working on it. Try again in a moment." },
    rateLimited: { title: 'Too many requests', body: 'Wait a moment before trying again.' },
    unknown: { title: 'Something went wrong', body: 'The data could not be loaded. Try again.' },
  },
  retryIn: 'Try again in {{seconds}} s',
  retryAction: 'Retry',
  offline: 'You are offline – showing the last loaded data',
  refreshFailed: 'Could not refresh the data.',
} as const
