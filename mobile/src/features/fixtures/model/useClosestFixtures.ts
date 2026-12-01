// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ApiError } from '@/shared/api/apiError'
import { loadErrorOf } from '@/shared/api/loadError'
import { refetchWithFeedback } from '@/shared/api/refetchWithFeedback'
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
  | { status: 'error'; error: ApiError }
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
  // Also offline: React Query pauses requests instead of failing them.
  const loadError = loadErrorOf(query)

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

    if (loadError) {
      return { status: 'error', error: loadError }
    }

    // A failed refresh keeps the loaded fixtures on screen.
    return query.data
      ? { status: 'ready', fixtures: query.data.fixtures.slice(0, CLOSEST_FIXTURES_LIMIT) }
      : { status: 'loading' }
  }

  return {
    state: getState(),
    isRefreshing: query.isRefetching && !loadError,
    // The retry of a load error is in flight.
    isRetrying: loadError !== null && query.isFetching,
    // Pull-to-refresh and the retry of the screen: a failure with fixtures on screen goes to the snackbar.
    refresh: () => {
      location.retry()

      // refetch() ignores `enabled` – never send the placeholder position.
      if (location.position) {
        void refetchWithFeedback(query.refetch)
      }
    },
    requestPermission: location.requestPermission,
  }
}
