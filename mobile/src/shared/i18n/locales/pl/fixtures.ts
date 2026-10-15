import { type Translation } from '../en'

export default {
  title: 'Wydarzenia w pobliżu',
  count_one: '{{count}} wydarzenie',
  count_few: '{{count}} wydarzenia',
  count_many: '{{count}} wydarzeń',
  count_other: '{{count}} wydarzenia',
  view: {
    map: 'Mapa',
    list: 'Lista',
  },
  search: {
    placeholder: 'Szukaj lokalizacji',
  },
  filters: {
    open: 'Filtry',
    sport: 'Sport',
    league: 'Liga',
    all: 'Wszystkie',
    allLeagues: 'Wszystkie',
    dates: 'Daty',
    dateFrom: 'Od',
    dateTo: 'Do',
    clearDate: 'Wyczyść datę',
    radius: 'Promień wyszukiwania',
    clear: 'Wyczyść filtry',
  },
  map: {
    searchArea: 'Szukaj w tym obszarze',
    myLocation: 'Wróć do mojej lokalizacji',
    close: 'Zamknij',
    loadingMore: 'Wczytywanie kolejnych wydarzeń…',
    expand: 'Pokaż więcej',
    collapse: 'Pokaż mniej',
  },
  card: {
    imagePlaceholder: 'Brak zdjęcia wydarzenia',
  },
  empty: {
    title: 'Brak wydarzeń',
    body: 'Spróbuj zwiększyć promień lub zmienić filtry.',
  },
} as const satisfies Translation['fixtures']
