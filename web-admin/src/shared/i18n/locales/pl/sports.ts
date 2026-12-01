// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Translation } from '../en'

const sports: Translation['sports'] = {
  description: 'Dyscypliny dostępne w aplikacji. Usunięcie sportu usuwa też jego ligi, sezony i wydarzenia.',
  empty: 'Brak sportów dla wybranych filtrów.',
  staleData: 'Nie udało się odświeżyć sportów — widoczne dane mogą być nieaktualne.',
  retry: 'Spróbuj ponownie',
  firstPage: 'Przejdź do pierwszej strony',
  results_one: '{{count}} sport',
  results_few: '{{count}} sporty',
  results_many: '{{count}} sportów',
  results_other: '{{count}} sportu',
  filters: {
    label: 'Filtry sportów',
    search: 'Szukaj po nazwie',
    provider: 'Dostawca',
    showDeleted: 'Pokaż usunięte',
    clear: 'Wyczyść filtry',
  },
  columns: {
    sport: 'Sport',
    leagues: 'Ligi',
    active: 'Aktywny',
    provider: 'Dostawca',
    actions: 'Akcje',
  },
  monitoredCount: 'Monitorowane ligi: {{count}}',
  activeHint: 'Aktywny = ma co najmniej jedną monitorowaną ligę',
  deleted: 'Usunięty',
  pagination: {
    sportsPerPage: 'Sportów na stronę:',
  },
  actions: {
    edit: 'Zmień nazwę {{name}}',
    delete: 'Usuń {{name}}',
    editHint: 'Zmień nazwę',
    deleteHint: 'Usuń',
  },
  form: {
    name: 'Nazwa',
    close: 'Zamknij',
    importHint: 'Sporty dostawcy danych importuje się przez Katalog.',
    errors: {
      nameRequired: 'Podaj nazwę.',
      nameTooLong: 'Nazwa może mieć najwyżej 100 znaków.',
    },
  },
  create: {
    button: 'Dodaj sport',
    title: 'Nowy sport',
    save: 'Dodaj',
  },
  edit: {
    title: 'Zmień nazwę sportu',
    save: 'Zapisz',
  },
  confirm: {
    back: 'Wróć',
    delete: {
      title: 'Usunąć sport?',
      message: '„{{name}}” zostanie usunięty razem ze wszystkim, co jest do niego przypisane:',
      leagues_one: '{{count}} liga (jej monitorowanie zostanie wyłączone)',
      leagues_few: '{{count}} ligi (ich monitorowanie zostanie wyłączone)',
      leagues_many: '{{count}} lig (ich monitorowanie zostanie wyłączone)',
      leagues_other: '{{count}} ligi (ich monitorowanie zostanie wyłączone)',
      seasonsAndFixtures: 'wszystkie sezony i wydarzenia tych lig',
      syncWontRestore: 'Synchronizacja nie przywróci usuniętego sportu.',
      softDelete: 'Rekordy pozostają w bazie z datą usunięcia na potrzeby audytu.',
      confirm: 'Usuń',
    },
  },
  feedback: {
    create: 'Dodano sport.',
    edit: 'Zmieniono nazwę sportu.',
    delete: 'Usunięto sport.',
  },
  details: {
    title: 'Szczegóły sportu',
    backToList: 'Wróć do sportów',
    notFound: {
      title: 'Nie znaleziono sportu',
      message: 'Sport nie istnieje lub link jest nieprawidłowy.',
    },
    staleData: 'Nie udało się odświeżyć sportu — widoczne dane mogą być nieaktualne.',
    deletedBanner:
      'Usunięto {{date}} razem z ligami, sezonami i wydarzeniami. Rekord jest zachowany do audytu i nie można go już zmieniać.',
    active: 'Aktywny',
    inactive: 'Nieaktywny',
    leaguesSummary_one: '{{count}} liga',
    leaguesSummary_few: '{{count}} ligi',
    leaguesSummary_many: '{{count}} lig',
    leaguesSummary_other: '{{count}} ligi',
    monitoredSummary: 'monitorowane: {{count}}',
    description: {
      empty: 'Tutaj pojawi się opis sportu (np. zasady, sprzęt, przebieg rozgrywki).',
    },
    gallery: {
      empty: 'Tutaj pojawią się zdjęcia związane ze sportem.',
    },
    info: {
      title: 'Szczegóły',
      leagues: 'Ligi',
      leaguesCount: 'Wszystkie',
      monitoredCount: 'Monitorowane',
      active: 'Aktywny',
      activeYes: 'Tak – ma monitorowaną ligę',
      activeNo: 'Nie',
      fixtures: 'Wydarzenia tego sportu',
      sync: 'Synchronizacja',
      provider: 'Dostawca',
      providerId: 'ID u dostawcy',
      record: 'Rekord',
      createdOn: 'Utworzono',
      modifiedOn: 'Zmieniono',
      deletedOn: 'Usunięto',
    },
    leagues: {
      title: 'Ligi',
      subtitle: 'Ligi tego sportu z monitorowaniem i bieżącym sezonem.',
      empty: 'Do tego sportu nie przypisano żadnej ligi.',
      error: 'Nie udało się wczytać lig.',
      retry: 'Spróbuj ponownie',
      deleted: 'Usunięta',
      monitored: 'Monitorowana',
      notMonitored: 'Niemonitorowana',
      columns: {
        league: 'Liga',
        country: 'Kraj',
        currentSeason: 'Bieżący sezon',
        monitoring: 'Monitorowanie',
        provider: 'Dostawca',
      },
    },
  },
}

export default sports
