// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

export default {
  profile: {
    title: 'Profile',
    guestTitle: 'Your Sporeo account',
    guestBody:
      'Sign in to save your favourite games and get reminders before kick-off. Browsing events stays open to everyone.',
    memberSince: 'Member since {{date}}',
    sections: {
      session: 'Signing in',
      legal: 'Legal',
      danger: 'Danger zone',
    },
  },
  legal: {
    mapsTerms: 'Google Maps Terms of Service',
    privacy: 'Google Privacy Policy',
    description: 'Location search is provided by Google Maps.',
  },
  editName: {
    action: 'Change the display name',
    title: 'Display name',
    save: 'Save',
  },
  signOut: {
    action: 'Sign out',
    description: 'On this device only.',
  },
  signOutEverywhere: {
    action: 'Sign out everywhere',
    description: 'On every device signed in to your account.',
    title: 'Sign out everywhere?',
    body: 'Every device signed in to your account, this one included, will have to sign in again. The other devices may take up to 10 minutes.',
    confirm: 'Sign out everywhere',
    done: 'You have been signed out on every device.',
  },
  deleteAccount: {
    action: 'Delete account',
    description: 'Removes your account and its data for good.',
    title: 'Delete account',
    warningTitle: 'This cannot be undone',
    consequences: {
      data: 'Your account and profile are deleted at once and for good.',
      sessions: 'Every device signed in to your account is signed out.',
      email: 'You can create a new, empty account with the same e-mail address later.',
    },
    passwordPrompt: 'Enter your password to confirm that it is you.',
    submit: 'Delete my account',
    done: 'Your account has been deleted.',
  },
} as const
