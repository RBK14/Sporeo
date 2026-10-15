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
  actions: {
    done: 'Gotowe',
  },
  location: {
    title: 'Potrzebny dostęp do lokalizacji',
    body: 'Sporeo pokazuje wydarzenia w Twojej okolicy. Zezwól na dostęp do lokalizacji, aby zobaczyć mapę i listę wydarzeń.',
    blockedBody: 'Dostęp do lokalizacji jest wyłączony dla Sporeo. Włącz go w ustawieniach systemu, aby zobaczyć wydarzenia w pobliżu.',
    grant: 'Zezwól na lokalizację',
    openSettings: 'Otwórz ustawienia',
    locating: 'Ustalanie lokalizacji…',
    unavailableTitle: 'Lokalizacja niedostępna',
    unavailableBody: 'Nie udało się ustalić Twojej pozycji. Sprawdź, czy usługi lokalizacji są włączone.',
  },
} as const satisfies Translation['common']
