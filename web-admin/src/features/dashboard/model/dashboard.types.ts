// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

// View-ready dashboard data derived from AdminDashboardResponse (counts normalized to numbers).
import { type AdminDashboardRecentFixtureResponse } from '../api/generated/models'

export interface DashboardCounters {
  fixtures: number
  sports: number
  leagues: number
  monitoredLeagues: number
  venuesNeedingReview: number
  manuallyLockedFixtures: number
  postponedOrCancelledFixtures: number
}

// The API shape is already view-ready – nothing to normalize.
export type DashboardRecentFixture = AdminDashboardRecentFixtureResponse

export interface DashboardSportFixtures {
  sportId: string
  sportName: string
  fixtures: number
  // Fixtures of the sport relative to the sport with the most fixtures (0–1).
  fixturesRatio: number
}

export interface DashboardData {
  counters: DashboardCounters
  recentFixtures: DashboardRecentFixture[]
  // Sorted by the number of fixtures, largest first.
  fixturesBySport: DashboardSportFixtures[]
  generatedOn: string
}
