// View-ready dashboard data derived from AdminDashboardResponse (counts normalized to numbers).

export interface DashboardCounters {
  fixtures: number
  upcomingFixtures: number
  sports: number
  leagues: number
  seasons: number
  monitoredLeagues: number
  venuesNeedingReview: number
  manuallyLockedFixtures: number
  postponedOrCancelledFixtures: number
}

export interface DashboardRecentFixture {
  id: string
  name: string
  startDate: string
  status: string
  sportName: string
  leagueName: string | null
  syncState: string
  lastChangedOn: string
}

export interface DashboardSportFixtures {
  sportId: string
  sportName: string
  fixtures: number
  upcomingFixtures: number
  // Fixtures of the sport relative to the sport with the most fixtures (0–1).
  fixturesRatio: number
  // Upcoming fixtures relative to all fixtures of the sport (0–1).
  upcomingRatio: number
}

export interface DashboardData {
  counters: DashboardCounters
  recentFixtures: DashboardRecentFixture[]
  fixturesBySport: DashboardSportFixtures[]
  generatedOn: string
}
