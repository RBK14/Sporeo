import { type Translation } from '../en'

export default {
  title: 'Wydarzenia w pobliżu',
  subtitle: 'Najbliższe w promieniu {{distance}} · kolejne {{days}} dni',
  empty: {
    title: 'Brak wydarzeń w pobliżu',
    body: 'W tej odległości nie ma wydarzeń w najbliższych dniach.',
  },
  errors: {
    offlineTitle: 'Brak połączenia z internetem',
    offlineBody: 'Nie można wysłać zapytania. Sprawdź połączenie i spróbuj ponownie.',
    genericTitle: 'Nie udało się pobrać wydarzeń',
    genericBody: 'Spróbuj ponownie później.',
  },
} as const satisfies Translation['home']
