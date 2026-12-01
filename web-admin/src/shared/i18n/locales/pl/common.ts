// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Translation } from '../en'

const common: Translation['common'] = {
  fixtureStatus: {
    Scheduled: 'Zaplanowane',
    Live: 'Na żywo',
    Postponed: 'Przełożone',
    Cancelled: 'Odwołane',
    Finished: 'Zakończone',
    Unknown: 'Nieznany',
  },
  syncState: {
    Synced: 'Zsynchronizowane',
    ManuallyLocked: 'Zablokowane ręcznie',
    LocalOnly: 'Tylko lokalne',
  },
  geocodingStatus: {
    Pending: 'Oczekuje',
    Resolved: 'Zlokalizowany',
    NotFound: 'Nie znaleziono',
    Failed: 'Błąd',
  },
  provider: {
    none: 'Brak dostawcy',
    id: 'ID u dostawcy: {{id}}',
    all: 'Wszystkie',
  },
  deletedOn: 'Usunięto {{date}}',
  details: {
    comingSoon: 'Wkrótce',
    comingSoonHint: 'API jeszcze tego nie obsługuje.',
    cover: {
      add: 'Dodaj zdjęcie główne',
    },
    description: {
      title: 'Opis',
    },
    gallery: {
      title: 'Zdjęcia',
      add: 'Dodaj zdjęcia',
    },
  },
  yes: 'Tak',
  no: 'Nie',
  pagination: {
    displayedRows: '{{from}}–{{to}} z {{count}}',
    first: 'Pierwsza strona',
    previous: 'Poprzednia strona',
    next: 'Następna strona',
    last: 'Ostatnia strona',
  },
  states: {
    loading: 'Ładowanie…',
    errorTitle: 'Coś poszło nie tak',
    errorMessage: 'Nie udało się pobrać danych. Spróbuj ponownie później.',
  },
}

export default common
