import { type Translation } from '../en'

const catalog: Translation['catalog'] = {
  description: 'Sporty i ligi oferowane przez dostawcę danych. Katalog jest przechowywany w cache do 12 godzin.',
  info: 'Włączenie monitorowania importuje brakujący sport i ligę, a pierwsza synchronizacja wydarzeń rozpocznie się w tle.',
  empty: 'Katalog dostawcy jest pusty.',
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
    providerName: 'Nazwa dostawcy',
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
  saveError: 'Nie udało się zapisać zmian. Spróbuj ponownie.',
  saveConflict: 'Katalog zmienił się w międzyczasie — dane zostały odświeżone. Sprawdź zmiany i zapisz ponownie.',
  staleData: 'Nie udało się odświeżyć katalogu — widoczne dane mogą być nieaktualne.',
  retry: 'Spróbuj ponownie',
  firstPage: 'Przejdź do pierwszej strony',
  unsavedChanges: 'Masz niezapisane zmiany monitorowania. Opuścić stronę i je odrzucić?',
  pagination: {
    sportsPerPage: 'Sportów na stronę:',
  },
}

export default catalog
