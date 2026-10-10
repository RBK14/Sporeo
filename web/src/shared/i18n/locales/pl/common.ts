import { type Translation } from '../en'

const common: Translation['common'] = {
  fixtureStatus: {
    Scheduled: 'Zaplanowane',
    Postponed: 'Przełożone',
    Cancelled: 'Odwołane',
    Finished: 'Zakończone',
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
