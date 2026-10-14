import { type InfiniteData, keepPreviousData } from '@tanstack/react-query'

import { useGetNearbyFixturesInfinite } from '../api/generated/fixturesApi'
import {
  type GetNearbyFixturesParams,
  type PagedResponseOfNearbyFixtureListItemResponse,
} from '../api/generated/models'

import { type NearbyFixture, toNearbyFixture } from './nearbyFixture'

type NearbyFixturesPage = PagedResponseOfNearbyFixtureListItemResponse
type PageParam = GetNearbyFixturesParams['PageNumber']

export interface NearbyFixtures {
  // Ordered by distance from the search origin, then by start date (server order).
  fixtures: NearbyFixture[]
}

const selectNearbyFixtures = (data: InfiniteData<NearbyFixturesPage, PageParam>): NearbyFixtures => {
  const fixtures = new Map<string, NearbyFixture>()

  // Rows can shift between pages while paging – keep the first occurrence of each fixture.
  for (const page of data.pages) {
    for (const item of page.items) {
      if (!fixtures.has(item.id)) {
        fixtures.set(item.id, toNearbyFixture(item))
      }
    }
  }

  return { fixtures: [...fixtures.values()] }
}

// Paged nearby fixtures shared by the map and the list (same params = same cache entry).
export const useNearbyFixtures = (params: GetNearbyFixturesParams) =>
  useGetNearbyFixturesInfinite<NearbyFixtures>(params, {
    query: {
      initialPageParam: 1,
      getNextPageParam: (lastPage) => (lastPage.hasNextPage ? Number(lastPage.pageNumber) + 1 : undefined),
      select: selectNearbyFixtures,
      // Keep the old results on screen while new filters load.
      placeholderData: keepPreviousData,
    },
  })
