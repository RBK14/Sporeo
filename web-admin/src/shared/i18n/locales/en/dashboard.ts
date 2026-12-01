// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

export default {
  subtitle: 'Overview of Sporeo data',
  generatedOn: 'Data as of {{date}}',
  counters: {
    fixtures: 'Fixtures',
    sports: 'Sports',
    leagues: 'Leagues',
    monitoredLeagues: 'Monitored leagues',
    venuesNeedingReview: 'Venues to review',
    manuallyLockedFixtures: 'Manually locked',
    postponedOrCancelledFixtures: 'Postponed / cancelled',
  },
  recentFixtures: {
    viewAll: 'View all',
    title: 'Recently changed fixtures',
    lastChanged: 'Changed {{date}}',
    empty: 'No recently changed fixtures.',
  },
  fixturesBySport: {
    title: 'Fixtures by sport',
    tooltip: '{{fixtures}} fixtures',
    empty: 'No sports yet.',
  },
} as const
