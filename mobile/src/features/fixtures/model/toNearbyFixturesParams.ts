// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Coordinates } from '@/shared/hooks/useDeviceLocation'

import { type GetNearbyFixturesParams } from '../api/generated/models'

import { type FixtureFilters, fromDateKey } from './fixtureFilters'

// Finished and cancelled fixtures are never shown – only what can still be attended.
// An unrecognized provider status (Unknown) does not hide a fixture that may still take place.
const LISTED_STATUSES = ['Scheduled', 'Live', 'Postponed', 'Unknown']

// ~11 m – keeps the query key stable while the GPS fix jitters.
const roundCoordinate = (value: number) => Math.round(value * 10_000) / 10_000

const startOfDayIso = (key: string | null) => fromDateKey(key ?? '')?.toISOString()

const endOfDayIso = (key: string | null) => {
  const date = fromDateKey(key ?? '')

  if (!date) {
    return undefined
  }

  date.setHours(23, 59, 59, 999)
  return date.toISOString()
}

export const toNearbyFixturesParams = (filters: FixtureFilters, origin: Coordinates): GetNearbyFixturesParams => ({
  Latitude: roundCoordinate(origin.latitude),
  Longitude: roundCoordinate(origin.longitude),
  RadiusInMeters: filters.radiusKm * 1000,
  SportId: filters.sportId ?? undefined,
  LeagueId: filters.leagueId ?? undefined,
  DateFrom: startOfDayIso(filters.dateFrom),
  DateTo: endOfDayIso(filters.dateTo),
  Statuses: LISTED_STATUSES,
})
