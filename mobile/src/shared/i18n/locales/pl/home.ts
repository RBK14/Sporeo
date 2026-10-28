import { type Translation } from '../en'

export default {
  title: 'Wydarzenia w pobliżu',
  subtitle: 'Najbliższe w promieniu {{distance}} · kolejne {{days}} dni',
  empty: {
    title: 'Brak wydarzeń w pobliżu',
    body: 'W tej odległości nie ma wydarzeń w najbliższych dniach.',
  },
} as const satisfies Translation['home']
