import { isNotFoundError, retryUnlessNotFound } from '@/shared/api/errors'

import { useGetFixtureDetails } from '../api/generated/fixturesApi'

import { toFixtureDetails } from './fixtureDetails'

// One fixture for the details screen. A 404 (unknown or no longer public fixture) is not retried.
export function useFixtureDetails(fixtureId: string) {
  const query = useGetFixtureDetails(fixtureId, {
    query: { select: toFixtureDetails, retry: retryUnlessNotFound },
  })

  return {
    fixture: query.data,
    isPending: query.isPending,
    isNotFound: !query.data && isNotFoundError(query.error),
    // A failed refresh keeps the loaded fixture on screen.
    isLoadError: query.isError && !query.data,
    isRefetching: query.isRefetching,
    refetch: () => void query.refetch(),
  }
}
