import {
  type AdminDashboardCountersResponse,
  type AdminDashboardResponse,
  type AdminDashboardSportFixturesResponse,
} from '../api/generated/models'
import { type DashboardCounters, type DashboardData, type DashboardSportFixtures } from './dashboard.types'

// The API serializes 64-bit counts as `number | string`.
const toCount = (value: number | string): number => {
  const count = Number(value)

  return Number.isFinite(count) ? count : 0
}

const mapCounters = (counters: AdminDashboardCountersResponse): DashboardCounters => ({
  fixtures: toCount(counters.fixtures),
  upcomingFixtures: toCount(counters.upcomingFixtures),
  sports: toCount(counters.sports),
  leagues: toCount(counters.leagues),
  seasons: toCount(counters.seasons),
  monitoredLeagues: toCount(counters.monitoredLeagues),
  venuesNeedingReview: toCount(counters.venuesNeedingReview),
  manuallyLockedFixtures: toCount(counters.manuallyLockedFixtures),
  postponedOrCancelledFixtures: toCount(counters.postponedOrCancelledFixtures),
})

const mapFixturesBySport = (items: AdminDashboardSportFixturesResponse[]): DashboardSportFixtures[] => {
  const counted = items.map((item) => ({
    sportId: item.sportId,
    sportName: item.sportName,
    fixtures: toCount(item.fixtures),
    upcomingFixtures: toCount(item.upcomingFixtures),
  }))
  const maxFixtures = Math.max(1, ...counted.map(({ fixtures }) => fixtures))

  return counted.map((item) => ({
    ...item,
    fixturesRatio: item.fixtures / maxFixtures,
    upcomingRatio: item.fixtures > 0 ? Math.min(1, item.upcomingFixtures / item.fixtures) : 0,
  }))
}

export const mapDashboard = (response: AdminDashboardResponse): DashboardData => ({
  counters: mapCounters(response.counters),
  recentFixtures: response.recentFixtures.map((fixture) => ({ ...fixture })),
  fixturesBySport: mapFixturesBySport(response.fixturesBySport),
  generatedOn: response.generatedOn,
})
