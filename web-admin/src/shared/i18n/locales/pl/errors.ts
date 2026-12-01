// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Translation } from '../en'

const errors: Translation['errors'] = {
  // Keyed like the API error codes: Sport.NotFound is codes.Sport.NotFound (see getErrorMessage).
  codes: {
    Account: {
      DisplayNameRequired: 'Podaj nazwę wyświetlaną.',
      EmailRequired: 'Podaj adres e-mail.',
      EmailTaken: 'Konto z tym adresem e-mail już istnieje.',
      EmailTooLong: 'Adres e-mail może mieć najwyżej 256 znaków.',
      IncorrectPassword: 'Hasło jest nieprawidłowe.',
      InvalidConfirmationToken: 'Link potwierdzający jest nieprawidłowy lub wygasł. Poproś o nowy.',
      InvalidDisplayNameLength: 'Nazwa wyświetlana musi mieć od 2 do 50 znaków.',
      InvalidEmail: 'Adres e-mail jest nieprawidłowy.',
      InvalidPassword: 'Co najmniej 8 znaków, w tym cyfra, mała i wielka litera.',
      InvalidResetToken: 'Link do resetu hasła jest nieprawidłowy lub wygasł. Poproś o nowy.',
      LastAdministrator: 'Ostatni administrator nie może stracić roli ani zostać usunięty. Najpierw nadaj rolę innemu kontu.',
      NotFound: 'Żadne konto nie używa tego adresu e-mail.',
      PasswordRequired: 'Podaj hasło.',
      TokenRequired: 'Link jest niepełny. Poproś o nowy.',
      UserIdRequired: 'Link jest niepełny. Poproś o nowy.',
    },
    AdminCommands: {
      FieldRequired: 'To pole jest wymagane.',
      PayloadRequired: 'Żądanie jest puste.',
      ValueTooLong: 'Wartość jest za długa.',
    },
    AdminDashboard: {
      RecentFixturesLimitOutOfRange: 'Liczba ostatnich wydarzeń musi wynosić od 1 do 20.',
    },
    AdminFilters: {
      EmptyId: 'Filtr zawiera pusty identyfikator.',
      InvalidFixtureStatus: 'Filtr statusu zawiera nieznany status wydarzenia.',
      InvalidGeocodingStatus: 'Filtr lokalizacji zawiera nieznany status.',
      InvalidSyncState: 'Filtr synchronizacji zawiera nieznany stan.',
      UnknownProvider: 'Filtr dostawcy zawiera nieznanego dostawcę.',
    },
    AdminFixtureFilters: {
      InvalidDateRange: 'Data początkowa nie może być późniejsza niż końcowa.',
      InvalidStatus: 'Filtr statusu zawiera nieznany status wydarzenia.',
      InvalidSyncState: 'Filtr synchronizacji zawiera nieznany stan.',
      ProviderIdTooLong: 'ID u dostawcy jest za długie.',
      ProviderKeyRequired: 'Wybierz dostawcę, aby szukać po jego ID.',
      Required: 'Brak filtrów.',
      SearchTermTooLong: 'Szukany tekst jest za długi.',
    },
    AdminLeagueFilters: {
      Required: 'Brak filtrów.',
      SearchTermTooLong: 'Szukany tekst jest za długi.',
    },
    AdminSportFilters: {
      Required: 'Brak filtrów.',
      SearchTermTooLong: 'Szukany tekst jest za długi.',
    },
    AdminVenueFilters: {
      CityTooLong: 'Nazwa miasta jest za długa.',
      CountryTooLong: 'Nazwa kraju jest za długa.',
      InvalidGeocodingStatus: 'Filtr lokalizacji zawiera nieznany status.',
      Required: 'Brak filtrów.',
      SearchTermTooLong: 'Szukany tekst jest za długi.',
    },
    Auth: {
      Forbidden: 'Nie masz uprawnień do tej operacji.',
      Unauthorized: 'Sesja wygasła. Zaloguj się ponownie.',
    },
    Catalog: {
      IdentityMismatch: 'Katalog zmienił się w międzyczasie i został odświeżony. Sprawdź zmiany i zapisz ponownie.',
      InvalidRequest: 'W zmianach brakuje identyfikatora dostawcy.',
      ItemNotFoundInCache: 'Zmieniona pozycja nie występuje już w katalogu dostawcy. Katalog został odświeżony.',
      Unavailable: 'Katalog dostawcy jeszcze się ładuje. Spróbuj ponownie za chwilę.',
      UnknownProvider: 'Dostawca nie jest obsługiwany.',
    },
    Error: {
      NullValue: 'Brakuje wymaganej wartości.',
      ValidationFailure: 'Niektóre wartości zostały odrzucone. Sprawdź je i spróbuj ponownie.',
    },
    ExternalFixtures: {
      InvalidPayload: 'Dostawca zwrócił nieprawidłowe dane.',
      MissingSeasonId: 'Sezon nie ma ID u dostawcy.',
      Permanent: 'Dostawca odrzucił żądanie.',
      ProviderNotRegistered: 'Dostawca nie jest skonfigurowany.',
      RateLimited: 'Limit zapytań do dostawcy został wyczerpany. Spróbuj ponownie później.',
      Transient: 'Dostawca nie odpowiedział poprawnie. Spróbuj ponownie za chwilę.',
      Unauthorized: 'Dostawca odrzucił dane dostępowe API.',
      Unavailable: 'Dostawca jest chwilowo niedostępny.',
    },
    ExternalProvider: {
      EmptyProviderId: 'Podaj ID u dostawcy.',
      InvalidKey: 'Klucz dostawcy jest nieprawidłowy.',
      ProviderIdTooLong: 'ID u dostawcy może mieć najwyżej 100 znaków.',
    },
    Fixture: {
      CancelledCannotBeUnlocked: 'Odwołane wydarzenie nie może wrócić do synchronizacji.',
      Deleted: 'Wydarzenie zostało w międzyczasie usunięte.',
      EmptyName: 'Podaj nazwę.',
      Finished: 'Wydarzenie się zakończyło i nie można go już zmienić.',
      InvalidStatus: 'Status jest nieznany.',
      InvalidStatusTransition: 'Wydarzenie nie może przejść do tego statusu.',
      LeagueIdRequiredForSeason: 'Wybierz ligę dla sezonu.',
      LockedForSync: 'Wydarzenie było edytowane ręcznie, więc nie jest synchronizowane.',
      NotFound: 'Wydarzenie już nie istnieje.',
      NotLinkedToProvider: 'Wydarzenie nie jest powiązane z dostawcą, więc nie może być synchronizowane.',
      SportIdRequired: 'Wybierz sport.',
      StartDateRequired: 'Podaj datę rozpoczęcia.',
    },
    FixtureFilters: {
      InvalidDateRange: 'Data początkowa nie może być późniejsza niż końcowa.',
      Required: 'Brak filtrów.',
    },
    Gateway: {
      BadGateway: 'Nie udało się połączyć z usługą. Spróbuj ponownie za chwilę.',
      PayloadTooLarge: 'Żądanie jest za duże.',
      RouteNotFound: 'Ta operacja jest niedostępna.',
      ServiceUnavailable: 'Usługa jest chwilowo niedostępna. Spróbuj ponownie za chwilę.',
      Timeout: 'Usługa nie odpowiedziała na czas. Spróbuj ponownie.',
    },
    League: {
      Deleted: 'Liga została w międzyczasie usunięta.',
      EmptyName: 'Podaj nazwę.',
      InconsistentHierarchy: 'Liga nie należy do wybranego sportu.',
      InvalidSportId: 'Wybierz sport.',
      NotFound: 'Liga już nie istnieje.',
      NotLinkedToProvider: 'Liga nie jest powiązana z dostawcą, więc nie może być synchronizowana.',
      SportIdRequired: 'Wybierz sport.',
    },
    Locking: {
      ResourceBusy: 'Rekord jest właśnie aktualizowany (np. przez synchronizację). Spróbuj ponownie za chwilę.',
    },
    NearbyFixtures: {
      InvalidRadius: 'Promień musi być większy od zera.',
      RadiusTooLarge: 'Promień nie może przekraczać 100 km.',
    },
    Pagination: {
      InvalidPageNumber: 'Numer strony jest nieprawidłowy.',
      InvalidPageSize: 'Rozmiar strony musi wynosić od 1 do 100.',
      Required: 'Brak stronicowania.',
    },
    Profile: {
      DisplayNameRequired: 'Podaj nazwę wyświetlaną.',
      InvalidDisplayNameLength: 'Nazwa wyświetlana musi mieć od 2 do 50 znaków.',
      NotFound: 'Profil jeszcze nie istnieje. Powstaje chwilę po rejestracji.',
    },
    RateLimit: {
      Exceeded: 'Zbyt wiele żądań. Spróbuj ponownie później.',
    },
    RateLimiting: {
      TooManyRequests: 'Zbyt wiele prób. Spróbuj ponownie później.',
    },
    Request: {
      Invalid: 'Żądanie jest nieprawidłowe.',
      MethodNotAllowed: 'Ta operacja jest niedostępna.',
      NotFound: 'Rekord już nie istnieje.',
      TooLarge: 'Żądanie jest za duże.',
      TooManyRequests: 'Zbyt wiele żądań. Spróbuj ponownie później.',
      UnsupportedMediaType: 'Format żądania nie jest obsługiwany.',
    },
    Season: {
      Deleted: 'Sezon został w międzyczasie usunięty.',
      EmptyName: 'Podaj nazwę.',
      InconsistentHierarchy: 'Sezon nie należy do wybranej ligi.',
      LeagueIdRequired: 'Wybierz ligę.',
      NotFound: 'Sezon już nie istnieje.',
    },
    Server: {
      Unexpected: 'Wystąpił nieoczekiwany błąd. Spróbuj ponownie.',
    },
    SignIn: {
      EmailNotConfirmed: 'Potwierdź adres e-mail przed zalogowaniem.',
      InvalidCredentials: 'Nieprawidłowy adres e-mail lub hasło.',
      LockedOut: 'Konto jest tymczasowo zablokowane po zbyt wielu nieudanych próbach. Spróbuj ponownie później.',
      SessionExpired: 'Sesja wygasła. Zaloguj się ponownie.',
    },
    Sport: {
      Deleted: 'Sport został w międzyczasie usunięty.',
      EmptyName: 'Podaj nazwę.',
      NotFound: 'Sport już nie istnieje.',
    },
    SyncFixtures: {
      BatchTooLarge: 'Zbyt wiele wydarzeń w jednej paczce.',
      FixturesEmpty: 'Brak wydarzeń do synchronizacji.',
      FixturesRequired: 'Brak wydarzeń do synchronizacji.',
    },
    Venue: {
      Address: {
        EmptyCity: 'Podaj miasto lub zostaw puste.',
        EmptyCountry: 'Podaj kraj.',
        EmptyStreet: 'Podaj ulicę.',
      },
      Coordinates: {
        InvalidLatitude: 'Szerokość geograficzna musi wynosić od -90 do 90.',
        InvalidLongitude: 'Długość geograficzna musi wynosić od -180 do 180.',
      },
      Deleted: 'Obiekt został w międzyczasie usunięty.',
      EmptyName: 'Podaj nazwę.',
      GeocodingRetryEmpty: 'Wybierz co najmniej jeden obiekt.',
      GeocodingRetryTooMany: 'Ponownie zlokalizować można najwyżej 100 obiektów naraz.',
      InvalidGeocodingFailureStatus: 'Status lokalizacji jest nieprawidłowy.',
      LockedForSync: 'Obiekt był edytowany ręcznie, więc nie jest synchronizowany.',
      NotFound: 'Obiekt już nie istnieje.',
      NotLinkedToProvider: 'Obiekt nie jest powiązany z dostawcą, więc nie może być synchronizowany.',
      ProviderMismatch: 'Obiekt jest powiązany z innym dostawcą.',
    },
  },
  // The fallback for a code without a message and for errors without a code (e.g. no connection).
  kinds: {
    network: 'Brak połączenia z serwerem. Sprawdź połączenie i spróbuj ponownie.',
    timeout: 'Serwer nie odpowiedział na czas. Spróbuj ponownie.',
    validation: 'Niektóre wartości zostały odrzucone. Sprawdź je i spróbuj ponownie.',
    unauthorized: 'Sesja wygasła. Zaloguj się ponownie.',
    forbidden: 'Nie masz uprawnień do tej operacji.',
    notFound: 'Rekord już nie istnieje. Mógł zostać w międzyczasie usunięty.',
    conflict: 'Dane zmieniły się w międzyczasie. Sprawdź je i spróbuj ponownie.',
    rateLimited: 'Zbyt wiele prób. Spróbuj ponownie później.',
    unavailable: 'Usługa jest chwilowo niedostępna. Spróbuj ponownie za chwilę.',
    server: 'Wystąpił nieoczekiwany błąd serwera. Spróbuj ponownie.',
    unknown: 'Coś poszło nie tak. Spróbuj ponownie.',
  },
}

export default errors
