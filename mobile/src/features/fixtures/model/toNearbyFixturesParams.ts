import { type Coordinates } from '@/shared/hooks/useDeviceLocation'

import { type GetNearbyFixturesParams } from '../api/generated/models'

import { type FixtureFilters, fromDateKey } from './fixtureFilters'

// One page size for the map and the list, so both share the same cached query.
export const NEARBY_PAGE_SIZE = 50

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
  PageSize: NEARBY_PAGE_SIZE,
  SportId: filters.sportId ?? undefined,
  LeagueId: filters.leagueId ?? undefined,
  DateFrom: startOfDayIso(filters.dateFrom),
  DateTo: endOfDayIso(filters.dateTo),
})
