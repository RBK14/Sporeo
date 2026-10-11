export default {
  subtitle: 'Overview of Sporeo data',
  generatedOn: 'Data as of {{date}}',
  counters: {
    fixtures: 'Fixtures',
    sports: 'Sports',
    leagues: 'Leagues',
    seasons: 'Seasons',
    monitoredLeagues: 'Monitored leagues',
    venuesNeedingReview: 'Venues to review',
    manuallyLockedFixtures: 'Manually locked',
    manuallyLockedHint: 'Counts fixtures from providers only. The list also shows manually edited local fixtures.',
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
