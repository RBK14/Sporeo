import { type Translation } from '../en'

export default {
  appName: 'Sporeo',
  tabs: {
    home: 'Start',
    nearby: 'W pobliżu',
    favorites: 'Ulubione',
  },
  header: {
    notifications: 'Powiadomienia',
    profile: 'Profil',
  },
  comingSoon: {
    badge: 'W przygotowaniu',
    title: 'Już wkrótce',
    favoritesTitle: 'Ulubione',
    favorites: 'Wkrótce zapiszesz tu ważne dla Ciebie mecze i znajdziesz je jednym dotknięciem.',
    profileTitle: 'Profil',
    profile: 'Tu znajdziesz swój profil, preferencje i ustawienia.',
    notificationsTitle: 'Powiadomienia',
    notifications: 'Przypomnienia o nadchodzących meczach i zmianach w terminarzu są w drodze.',
    backToEvents: 'Wróć do wydarzeń',
  },
  states: {
    loading: 'Ładowanie…',
    empty: 'Nic tu jeszcze nie ma.',
    errorTitle: 'Coś poszło nie tak',
    errorMessage: 'Nie udało się wczytać danych. Spróbuj ponownie później.',
    retry: 'Spróbuj ponownie',
  },
  errors: {
    mapsUnavailable: 'Nie udało się otworzyć aplikacji map.',
  },
  actions: {
    done: 'Gotowe',
    back: 'Wstecz',
    navigate: 'Nawiguj',
  },
  location: {
    title: 'Potrzebny dostęp do lokalizacji',
    body: 'Sporeo pokazuje wydarzenia w Twojej okolicy. Zezwól na dostęp do lokalizacji, aby zobaczyć mapę i listę wydarzeń.',
    blockedBody:
      'Dostęp do lokalizacji jest wyłączony dla Sporeo. Włącz go w ustawieniach systemu, aby zobaczyć wydarzenia w pobliżu.',
    grant: 'Zezwól na lokalizację',
    openSettings: 'Otwórz ustawienia',
    locating: 'Ustalanie lokalizacji…',
    unavailableTitle: 'Lokalizacja niedostępna',
    unavailableBody: 'Nie udało się ustalić Twojej pozycji. Sprawdź, czy usługi lokalizacji są włączone.',
  },
} as const satisfies Translation['common']
