// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

export default {
  adminPanel: 'Admin panel',
  navigation: 'Navigation',
  mainNavigation: 'Main navigation',
  openNavigation: 'Open navigation',
  collapseSidebar: 'Collapse sidebar',
  expandSidebar: 'Expand sidebar',
  logout: 'Log out',
  user: {
    menu: 'Account menu',
    signOutEverywhere: 'Log out of all devices',
    signOutEverywhereDialog: {
      title: 'Log out of all devices?',
      message: 'Every device signed in to your account, this one included, will have to sign in again.',
      note: 'Pages already open elsewhere keep working for up to 10 minutes.',
      back: 'Cancel',
      confirm: 'Log out everywhere',
      error: 'The sessions could not be ended. Please try again.',
    },
  },
  nav: {
    dashboard: 'Dashboard',
    fixtures: 'Fixtures',
    sports: 'Sports',
    leagues: 'Leagues',
    venues: 'Venues',
    catalog: 'Catalog',
    settings: 'Settings',
  },
  pages: {
    catalog: 'Provider catalog',
  },
  comingSoon: {
    title: 'Coming soon',
    message: 'This section is under construction.',
  },
  notFound: {
    title: 'Page not found',
    message: "The page you're looking for doesn't exist.",
    backToDashboard: 'Back to dashboard',
  },
} as const
