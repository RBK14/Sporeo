import { keepPreviousData } from '@tanstack/react-query'

import { useGetNearbyFixtures } from '../api/generated/fixturesApi'
import { type GetNearbyFixturesParams, type NearbyFixtureListItemResponse } from '../api/generated/models'

import { type NearbyFixture, toNearbyFixture } from './nearbyFixture'

export interface NearbyFixtures {
  // Ordered by distance from the search origin, then by start date (server order).
  fixtures: NearbyFixture[]
}

const selectNearbyFixtures = (items: NearbyFixtureListItemResponse[]): NearbyFixtures => ({
  fixtures: items.map(toNearbyFixture),
})

// Nearby fixtures shared by the map and the list (same params = same cache entry).
// The server returns every fixture within the radius in one response (capped at the soonest 500).
export const useNearbyFixtures = (params: GetNearbyFixturesParams) =>
  useGetNearbyFixtures<NearbyFixtures>(params, {
    query: {
      select: selectNearbyFixtures,
      // Keep the old results on screen while new filters load.
      placeholderData: keepPreviousData,
    },
  })
