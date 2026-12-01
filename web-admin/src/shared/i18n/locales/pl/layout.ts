// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Translation } from '../en'

const layout: Translation['layout'] = {
  adminPanel: 'Panel administratora',
  navigation: 'Nawigacja',
  mainNavigation: 'Nawigacja główna',
  openNavigation: 'Otwórz nawigację',
  collapseSidebar: 'Zwiń menu',
  expandSidebar: 'Rozwiń menu',
  logout: 'Wyloguj',
  user: {
    menu: 'Menu konta',
    signOutEverywhere: 'Wyloguj ze wszystkich urządzeń',
    signOutEverywhereDialog: {
      title: 'Wylogować ze wszystkich urządzeń?',
      message: 'Każde urządzenie zalogowane na Twoje konto, także to, będzie wymagało ponownego logowania.',
      note: 'Strony otwarte już gdzie indziej działają jeszcze do 10 minut.',
      back: 'Anuluj',
      confirm: 'Wyloguj wszędzie',
      error: 'Nie udało się zakończyć sesji. Spróbuj ponownie.',
    },
  },
  nav: {
    dashboard: 'Dashboard',
    fixtures: 'Wydarzenia',
    sports: 'Sporty',
    leagues: 'Ligi',
    venues: 'Obiekty',
    catalog: 'Katalog',
    settings: 'Ustawienia',
  },
  pages: {
    catalog: 'Katalog dostawcy',
  },
  comingSoon: {
    title: 'Wkrótce',
    message: 'Ta sekcja jest w przygotowaniu.',
  },
  notFound: {
    title: 'Nie znaleziono strony',
    message: 'Strona, której szukasz, nie istnieje.',
    backToDashboard: 'Wróć do dashboardu',
  },
}

export default layout
