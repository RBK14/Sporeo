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
  type SearchOrigin,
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
  const { sportId, leagueId, from, to, radiusKm, lat, lng, place } = useLocalSearchParams<FixtureSearchParams>()

  const filters = useMemo(
    () => parseFixtureFilters({ sportId, leagueId, from, to, radiusKm }),
    [sportId, leagueId, from, to, radiusKm],
  )
  const searchOrigin = useMemo(() => parseSearchOrigin({ lat, lng, place }), [lat, lng, place])

  const apply = useCallback(
    (nextFilters: FixtureFilters, nextOrigin: SearchOrigin | null) =>
      // setParams merges – undefined removes a param.
      router.setParams(toFixtureSearchParams(nextFilters, nextOrigin)),
    [router],
  )

  const changeFilters = useCallback(
    (patch: Partial<FixtureFilters>) => apply({ ...filters, ...patch }, searchOrigin),
    [apply, filters, searchOrigin],
  )

  return {
    filters,
    // null = search around the device position.
    origin: searchOrigin?.coordinates ?? null,
    // Name of the searched place; null for the device position.
    originLabel: searchOrigin?.label ?? null,
    hasActiveFilters: hasActiveFilters(filters),
    changeFilters,
    // A league belongs to one sport, so changing the sport clears it.
    changeSport: (nextSportId: string | null) => changeFilters({ sportId: nextSportId, leagueId: null }),
    clearFilters: () => apply(getDefaultFixtureFilters(), searchOrigin),
    // The label is the name of the place picked in the location search.
    setOrigin: (nextOrigin: Coordinates | null, label: string | null = null) =>
      apply(filters, nextOrigin && { coordinates: nextOrigin, label }),
    switchView: (view: FixturesView) => {
      // Built as unknown: the generated typed routes do not reliably list the group's index as "/".
      const target: unknown = {
        pathname: VIEW_PATHS[view],
        params: definedParams(toFixtureSearchParams(filters, searchOrigin)),
      }
      router.replace(target as Href)
    },
  }
}

export type FixtureFiltersState = ReturnType<typeof useFixtureFilters>
