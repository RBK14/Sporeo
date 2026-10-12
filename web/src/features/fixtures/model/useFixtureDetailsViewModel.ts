import { useEffect } from 'react'
import { getRouteApi } from '@tanstack/react-router'

import { getProblemKind } from '@/shared/api/problemKind'
import { useFeedbackSnackbar } from '@/shared/hooks/useFeedbackSnackbar'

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
//  - the action dialogs via useFixtureDialogs (shared with the fixtures list) and their success messages via
//    useFeedbackSnackbar.
export const useFixtureDetailsViewModel = () => {
  const { fixtureId } = fixtureDetailsRoute.useParams()
  const navigate = fixtureDetailsRoute.useNavigate()
  const feedback = useFeedbackSnackbar()
  const dialogs = useFixtureDialogs(feedback.show)

  const { data, error, isLoading, isError, isFetching, refetch } = useGetAdminFixtureDetails(fixtureId, {
    query: {
      select: mapFixtureDetails,
      // A missing fixture will not appear on retry – show the not-found state right away.
      retry: (failureCount, error) => !isMissingFixture(error) && failureCount < 3,
    },
  })

  // The API resolves an id regardless of its letter case, but the queries are keyed by the URL – a non-canonical id
  // (e.g. an uppercase link) is replaced, so the invalidation after a change, keyed by the API id, reaches this page.
  useEffect(() => {
    if (data && data.id !== fixtureId) {
      void navigate({ params: { fixtureId: data.id }, replace: true })
    }
  }, [data, fixtureId, navigate])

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

    dialogs,
    feedback,
  }
}
