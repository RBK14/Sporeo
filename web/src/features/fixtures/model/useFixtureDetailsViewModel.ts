import { getRouteApi } from '@tanstack/react-router'

import { getProblemKind } from '@/shared/api/problemKind'

import { useGetAdminFixtureDetails } from '../api/generated/fixturesApi'
import { mapFixtureDetails } from './mapFixtureDetails'
import { useFixtureDialogs } from './useFixtureDialogs'

const fixtureDetailsRoute = getRouteApi('/fixtures/$fixtureId')

// A malformed id in the URL is rejected with 400 – for the user it is the same as a missing fixture.
const isMissingFixture = (error: Parameters<typeof getProblemKind>[0]) => {
  const kind = getProblemKind(error)
  return kind === 'notFound' || kind === 'validation'
}

// ViewModel of the fixture details page. Owns:
//  - server state via React Query (the details include soft-deleted fixtures, so a deleted fixture stays on the
//    page in its deleted state),
//  - the action dialogs and the last success message via useFixtureDialogs (shared with the fixtures list).
export const useFixtureDetailsViewModel = () => {
  const { fixtureId } = fixtureDetailsRoute.useParams()
  const dialogs = useFixtureDialogs()

  const { data, error, isLoading, isError, isFetching, refetch } = useGetAdminFixtureDetails(fixtureId, {
    query: {
      select: mapFixtureDetails,
      // A missing fixture will not appear on retry – show the not-found state right away.
      retry: (failureCount, error) => !isMissingFixture(error) && failureCount < 3,
    },
  })

  return {
    fixture: data,
    isLoading,
    isNotFound: !data && !!error && isMissingFixture(error),
    // The fixture cannot be shown at all.
    isLoadError: isError && !data,
    // A background refetch (e.g. after a change) failed – the loaded data stays visible but may be outdated.
    isStale: isError && !!data,
    isFetching,
    retry: () => void refetch(),

    ...dialogs,
  }
}
