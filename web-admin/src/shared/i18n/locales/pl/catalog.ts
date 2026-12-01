// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Translation } from '../en'

const catalog: Translation['catalog'] = {
  description: 'Sporty i ligi oferowane przez dostawcę danych. Katalog jest odświeżany co 12 godzin.',
  info: 'Włączenie monitorowania importuje brakujący sport i ligę, a pierwsza synchronizacja wydarzeń rozpocznie się w tle.',
  empty: 'Katalog dostawcy jest pusty.',
  unavailableTitle: 'Katalog jest niedostępny',
  unavailable: 'Katalog dostawcy nie został jeszcze pobrany. Zwykle trwa to do minuty – spróbuj ponownie lub zleć odświeżenie.',
  refresh: 'Odśwież katalog',
  refreshRequested: 'Odświeżanie zlecone. Nowy katalog pojawi się za chwilę.',
  noLeagues: 'Ten sport nie ma lig.',
  importedSport: 'Zaimportowany',
  importedLeague: 'Zaimportowana',
  leagueStats_one: '{{count}} liga · monitorowane: {{monitored}}',
  leagueStats_few: '{{count}} ligi · monitorowane: {{monitored}}',
  leagueStats_many: '{{count}} lig · monitorowane: {{monitored}}',
  leagueStats_other: '{{count}} ligi · monitorowane: {{monitored}}',
  columns: {
    league: 'Liga',
    providerId: 'ID dostawcy',
    providerKey: 'Klucz dostawcy',
    status: 'Status',
    monitor: 'Monitoruj',
  },
  monitorLeague: 'Monitoruj {{name}}',
  changes_one: '{{count}} niezapisana zmiana',
  changes_few: '{{count}} niezapisane zmiany',
  changes_many: '{{count}} niezapisanych zmian',
  changes_other: '{{count}} niezapisanej zmiany',
  discard: 'Anuluj',
  save: 'Zapisz',
  saved: 'Zapisano zmiany monitorowania.',
  staleData: 'Nie udało się odświeżyć katalogu — widoczne dane mogą być nieaktualne.',
  retry: 'Spróbuj ponownie',
  firstPage: 'Przejdź do pierwszej strony',
  unsavedChanges: 'Masz niezapisane zmiany monitorowania. Opuścić stronę i je odrzucić?',
  pagination: {
    sportsPerPage: 'Sportów na stronę:',
  },
}

export default catalog
