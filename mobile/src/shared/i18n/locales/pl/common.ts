import { type Translation } from '../en'

export default {
  appName: 'Sporeo',
  screens: {
    fixtures: 'Wydarzenia',
  },
  states: {
    loading: 'Ładowanie…',
    empty: 'Nic tu jeszcze nie ma.',
    errorTitle: 'Coś poszło nie tak',
    errorMessage: 'Nie udało się wczytać danych. Spróbuj ponownie później.',
    retry: 'Spróbuj ponownie',
  },
} as const satisfies Translation['common']
