// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { toCount } from '@/shared/utils/toCount'

import {
  type AdminDashboardCountersResponse,
  type AdminDashboardResponse,
  type AdminDashboardSportFixturesResponse,
} from '../api/generated/models'
import { type DashboardCounters, type DashboardData, type DashboardSportFixtures } from './dashboard.types'

const mapCounters = (counters: AdminDashboardCountersResponse): DashboardCounters => ({
  fixtures: toCount(counters.fixtures),
  sports: toCount(counters.sports),
  leagues: toCount(counters.leagues),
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
  }))
  const maxFixtures = Math.max(1, ...counted.map(({ fixtures }) => fixtures))

  // Largest first, so the chart reads as a ranking; ties keep a stable alphabetical order.
  return counted
    .sort((a, b) => b.fixtures - a.fixtures || a.sportName.localeCompare(b.sportName))
    .map((item) => ({ ...item, fixturesRatio: item.fixtures / maxFixtures }))
}

export const mapDashboard = (response: AdminDashboardResponse): DashboardData => ({
  counters: mapCounters(response.counters),
  recentFixtures: response.recentFixtures,
  fixturesBySport: mapFixturesBySport(response.fixturesBySport),
  generatedOn: response.generatedOn,
})
