export default {
  greeting: 'Good day 👋',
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
    postponedOrCancelledFixtures: 'Postponed / cancelled',
  },
  recentFixtures: {
    title: 'Recently changed fixtures',
    lastChanged: 'Changed {{date}}',
    empty: 'No recently changed fixtures.',
  },
  fixturesBySport: {
    title: 'Fixtures by sport',
    legend: 'Full bar: all fixtures · filled part: upcoming',
    tooltip: '{{fixtures}} fixtures · {{upcoming}} upcoming',
    empty: 'No sports yet.',
  },
} as const
