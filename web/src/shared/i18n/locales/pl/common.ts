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
  states: {
    loading: 'Ładowanie…',
    errorTitle: 'Coś poszło nie tak',
    errorMessage: 'Nie udało się pobrać danych. Spróbuj ponownie później.',
  },
}

export default common
