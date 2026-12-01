// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

export default {
  appName: 'Sporeo',
  tabs: {
    home: 'Home',
    nearby: 'Nearby',
    favorites: 'Favorites',
  },
  header: {
    notifications: 'Notifications',
    profile: 'Profile',
  },
  comingSoon: {
    badge: 'In the works',
    title: 'Coming soon',
    favoritesTitle: 'Favorites',
    favorites: "Soon you'll be able to save the games you care about and find them here in one tap.",
    notificationsTitle: 'Notifications',
    notifications: 'Reminders about upcoming games and schedule changes are on their way.',
    backToEvents: 'Back to events',
  },
  favorites: {
    guestTitle: 'Keep your favourite games close',
    guestBody: 'Sign in to save the games you care about and find them here in one tap.',
  },
  states: {
    loading: 'Loading…',
    empty: 'Nothing here yet.',
    retry: 'Try again',
  },
  errors: {
    mapsUnavailable: "Couldn't open a maps app.",
  },
  actions: {
    done: 'Done',
    cancel: 'Cancel',
    back: 'Back',
    navigate: 'Navigate',
  },
  location: {
    title: 'Location access needed',
    body: 'Sporeo shows events around you. Allow location access to see the map and the list of events.',
    blockedBody: 'Location access is turned off for Sporeo. Turn it on in the system settings to see events near you.',
    grant: 'Allow location access',
    openSettings: 'Open settings',
    locating: 'Finding your location…',
    unavailableTitle: 'Location unavailable',
    unavailableBody: 'Your position could not be determined. Make sure location services are on.',
  },
} as const
