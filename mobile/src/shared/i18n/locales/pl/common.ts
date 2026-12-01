// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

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
    notificationsTitle: 'Powiadomienia',
    notifications: 'Przypomnienia o nadchodzących meczach i zmianach w terminarzu są w drodze.',
    backToEvents: 'Wróć do wydarzeń',
  },
  favorites: {
    guestTitle: 'Ulubione mecze pod ręką',
    guestBody: 'Zaloguj się, aby zapisywać ważne dla Ciebie mecze i znajdować je tu jednym dotknięciem.',
  },
  states: {
    loading: 'Ładowanie…',
    empty: 'Nic tu jeszcze nie ma.',
    retry: 'Spróbuj ponownie',
  },
  errors: {
    mapsUnavailable: 'Nie udało się otworzyć aplikacji map.',
  },
  actions: {
    done: 'Gotowe',
    cancel: 'Anuluj',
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
