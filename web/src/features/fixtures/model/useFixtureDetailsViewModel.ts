import { useEffect } from 'react'
import { getRouteApi } from '@tanstack/react-router'
import { useQueryClient } from '@tanstack/react-query'

import { isMissingRecord, retryUnlessMissing } from '@/shared/api/problemKind'
import { useFeedbackSnackbar } from '@/shared/hooks/useFeedbackSnackbar'

import { getGetAdminFixtureDetailsQueryKey, useGetAdminFixtureDetails } from '../api/generated/fixturesApi'
import { mapFixtureDetails } from './mapFixtureDetails'
import { useFixtureDialogs } from './useFixtureDialogs'

const fixtureDetailsRoute = getRouteApi('/_app/fixtures/$fixtureId')

// ViewModel of the fixture details page. Owns:
//  - server state via React Query (the details include soft-deleted fixtures, so a deleted fixture stays on the
//    page in its deleted state),
//  - the action dialogs via useFixtureDialogs (shared with the fixtures list) and their success messages via
//    useFeedbackSnackbar.
export const useFixtureDetailsViewModel = () => {
  const { fixtureId } = fixtureDetailsRoute.useParams()
  const navigate = fixtureDetailsRoute.useNavigate()
  const queryClient = useQueryClient()
  const feedback = useFeedbackSnackbar()
  const dialogs = useFixtureDialogs(feedback.show)

  const { data, error, isLoading, isError, isFetching, refetch } = useGetAdminFixtureDetails(fixtureId, {
    query: { select: mapFixtureDetails, retry: retryUnlessMissing },
  })

  // The API resolves an id regardless of its letter case, but the queries are keyed by the URL – a non-canonical id
  // (e.g. an uppercase link) is replaced, so the invalidation after a change, keyed by the API id, reaches this page.
  // The loaded fixture moves along, so the canonical page does not load it again.
  useEffect(() => {
    if (data && data.id !== fixtureId) {
      queryClient.setQueryData(
        getGetAdminFixtureDetailsQueryKey(data.id),
        queryClient.getQueryData(getGetAdminFixtureDetailsQueryKey(fixtureId)),
      )
      void navigate({ params: { fixtureId: data.id }, replace: true })
    }
  }, [data, fixtureId, navigate, queryClient])

  return {
    fixture: data,
    isLoading,
    isNotFound: !data && !!error && isMissingRecord(error),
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
