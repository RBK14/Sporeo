import { isNetworkError } from '@/shared/api/errors'
import { type Coordinates, useDeviceLocation } from '@/shared/hooks/useDeviceLocation'

import { addDaysKey, DEFAULT_RADIUS_KM, todayKey } from './fixtureFilters'
import { type NearbyFixture } from './nearbyFixture'
import { toNearbyFixturesParams } from './toNearbyFixturesParams'
import { useNearbyFixtures } from './useNearbyFixtures'

export const CLOSEST_FIXTURES_LIMIT = 5
// Same radius as the default Nearby search.
export const CLOSEST_FIXTURES_RADIUS_KM = DEFAULT_RADIUS_KM
export const CLOSEST_FIXTURES_DAYS = 14

// Never sent – the query stays disabled until the device position is known.
const NO_POSITION: Coordinates = { latitude: 0, longitude: 0 }

export type ClosestFixturesState =
  | { status: 'loading' }
  // How the user can fix it: grant the permission, open the system settings or locate again.
  | { status: 'no-location'; action: 'grant' | 'settings' | 'retry' }
  | { status: 'offline' }
  | { status: 'error' }
  | { status: 'ready'; fixtures: NearbyFixture[] }

// The few fixtures closest to the device in the coming days. Fixed search – no user filters.
export function useClosestFixtures() {
  const location = useDeviceLocation()
  const query = useNearbyFixtures(
    toNearbyFixturesParams(
      {
        sportId: null,
        leagueId: null,
        dateFrom: todayKey(),
        dateTo: addDaysKey(CLOSEST_FIXTURES_DAYS),
        radiusKm: CLOSEST_FIXTURES_RADIUS_KM,
      },
      location.position ?? NO_POSITION,
    ),
    { enabled: location.position !== null },
  )

  const getState = (): ClosestFixturesState => {
    if (location.status === 'pending' || location.isLocating) {
      return { status: 'loading' }
    }

    if (location.status === 'denied') {
      return { status: 'no-location', action: location.canAskAgain ? 'grant' : 'settings' }
    }

    if (!location.position) {
      return { status: 'no-location', action: 'retry' }
    }

    // A failed refresh keeps the loaded fixtures on screen.
    if (query.data) {
      return { status: 'ready', fixtures: query.data.fixtures.slice(0, CLOSEST_FIXTURES_LIMIT) }
    }

    // React Query pauses requests while offline instead of failing them.
    if (query.fetchStatus === 'paused' || isNetworkError(query.error)) {
      return { status: 'offline' }
    }

    return query.isError ? { status: 'error' } : { status: 'loading' }
  }

  return {
    state: getState(),
    isRefreshing: query.isRefetching,
    refresh: () => {
      location.retry()

      // refetch() ignores `enabled` – never send the placeholder position.
      if (location.position) {
        void query.refetch()
      }
    },
    requestPermission: location.requestPermission,
  }
}
