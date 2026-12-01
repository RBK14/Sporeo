// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Translation } from '../en'

export default {
  title: 'W pobliżu',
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
    close: 'Zamknij wyszukiwanie',
    clear: 'Wyczyść tekst',
    recent: 'Ostatnie',
    removeRecent: 'Usuń {{label}}',
    recentEmpty: 'Wpisz miasto lub region.',
    tooShort: 'Wpisz co najmniej 3 znaki.',
    noResults: 'Brak pasujących lokalizacji.',
    unavailable: 'Wyszukiwanie chwilowo niedostępne.',
    tooManyRequests: 'Zbyt wiele wyszukiwań. Spróbuj za chwilę.',
    offline: 'Brak połączenia – dostępne są tylko ostatnie lokalizacje.',
    selectedLocation: 'Wybrana lokalizacja',
    rankingInfo: {
      open: 'Jak działa ranking wyników',
      title: 'Wyniki wyszukiwania',
      body: 'Podczas wyszukiwania miejsc Google Maps pokazuje wyniki lokalne. Kilka czynników – przede wszystkim trafność, odległość i popularność – jest łączonych, aby pomóc znaleźć najlepsze wyniki wyszukiwania.',
      close: 'Zamknij',
    },
    staleOffline: 'Niedostępne offline',
    errors: {
      placeNotFound: 'To miejsce jest już niedostępne. Wyszukaj je ponownie.',
      tooManyRequests: 'Zbyt wiele wyszukiwań. Spróbuj za chwilę.',
      unavailable: 'Nie udało się pobrać tego miejsca. Spróbuj ponownie.',
    },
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
    myLocation: 'Wróć do mojej lokalizacji',
    close: 'Zamknij',
    loadingMore: 'Wczytywanie kolejnych wydarzeń…',
    expand: 'Pokaż więcej',
    collapse: 'Pokaż mniej',
  },
  card: {
    imagePlaceholder: 'Brak zdjęcia wydarzenia',
  },
  details: {
    title: 'Wydarzenie',
    date: 'Data',
    startTime: 'Godzina rozpoczęcia',
    location: 'Miejsce',
    openVenue: 'Otwiera szczegóły obiektu',
    competition: 'Rozgrywki',
    league: 'Liga',
    season: 'Sezon',
    sport: 'Sport',
    notFoundTitle: 'Nie znaleziono wydarzenia',
    notFoundBody: 'To wydarzenie już nie istnieje albo link jest nieprawidłowy.',
  },
  status: {
    scheduled: 'Zaplanowane',
    live: 'Na żywo',
    postponed: 'Przełożone',
    cancelled: 'Odwołane',
    finished: 'Zakończone',
    unknown: 'Nieznany',
  },
  empty: {
    title: 'Brak wydarzeń',
    body: 'Spróbuj zwiększyć promień lub zmienić filtry.',
  },
} as const satisfies Translation['fixtures']
