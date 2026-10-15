import { type Href, useLocalSearchParams, useRouter } from 'expo-router'
import { useCallback, useMemo } from 'react'

import { type Coordinates } from '@/shared/hooks/useDeviceLocation'

import {
  type FixtureFilters,
  getDefaultFixtureFilters,
  type FixtureSearchParams,
  hasActiveFilters,
  parseFixtureFilters,
  parseSearchOrigin,
  toFixtureSearchParams,
} from './fixtureFilters'

export type FixturesView = 'map' | 'list'

const VIEW_PATHS = { map: '/nearby', list: '/nearby/list' } as const

// Drops unset keys – router params cannot carry undefined values.
const definedParams = (params: FixtureSearchParams): Record<string, string> =>
  Object.fromEntries(Object.entries(params).filter((entry): entry is [string, string] => entry[1] !== undefined))

// Filters and the search origin live in the route params, so they survive switching
// between the map and the list and can come from a deep link.
export function useFixtureFilters() {
  const router = useRouter()
  const { sportId, leagueId, from, to, radiusKm, lat, lng } = useLocalSearchParams<FixtureSearchParams>()

  const filters = useMemo(
    () => parseFixtureFilters({ sportId, leagueId, from, to, radiusKm }),
    [sportId, leagueId, from, to, radiusKm],
  )
  const origin = useMemo(() => parseSearchOrigin({ lat, lng }), [lat, lng])

  const apply = useCallback(
    (nextFilters: FixtureFilters, nextOrigin: Coordinates | null) =>
      // setParams merges – undefined removes a param.
      router.setParams(toFixtureSearchParams(nextFilters, nextOrigin)),
    [router],
  )

  const changeFilters = useCallback(
    (patch: Partial<FixtureFilters>) => apply({ ...filters, ...patch }, origin),
    [apply, filters, origin],
  )

  return {
    filters,
    // null = search around the device position.
    origin,
    hasActiveFilters: hasActiveFilters(filters),
    changeFilters,
    // A league belongs to one sport, so changing the sport clears it.
    changeSport: (nextSportId: string | null) => changeFilters({ sportId: nextSportId, leagueId: null }),
    clearFilters: () => apply(getDefaultFixtureFilters(), origin),
    setOrigin: (nextOrigin: Coordinates | null) => apply(filters, nextOrigin),
    switchView: (view: FixturesView) => {
      // Built as unknown: the generated typed routes do not reliably list the group's index as "/".
      const target: unknown = {
        pathname: VIEW_PATHS[view],
        params: definedParams(toFixtureSearchParams(filters, origin)),
      }
      router.replace(target as Href)
    },
  }
}

export type FixtureFiltersState = ReturnType<typeof useFixtureFilters>
