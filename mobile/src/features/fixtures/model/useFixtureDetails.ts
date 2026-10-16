import { DETAILS_QUERY_OPTIONS, toDetailsState } from '@/shared/api/detailsQuery'

import { useGetFixtureDetails } from '../api/generated/fixturesApi'

import { toFixtureDetails } from './fixtureDetails'

// One fixture for the details screen.
export function useFixtureDetails(fixtureId: string) {
  const query = useGetFixtureDetails(fixtureId, {
    query: { select: toFixtureDetails, ...DETAILS_QUERY_OPTIONS },
  })

  const { data, ...state } = toDetailsState(query)
  return { fixture: data, ...state }
}
