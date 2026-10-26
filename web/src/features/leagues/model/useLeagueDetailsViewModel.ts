import { useEffect } from 'react'
import { getRouteApi } from '@tanstack/react-router'
import { useQueryClient } from '@tanstack/react-query'

import { isMissingRecord, retryUnlessMissing } from '@/shared/api/problemKind'
import { useFeedbackSnackbar } from '@/shared/hooks/useFeedbackSnackbar'

import { getGetAdminLeagueDetailsQueryKey, useGetAdminLeagueDetails } from '../api/generated/leaguesApi'
import { fromLeagueDetails, toLeagueDetails } from './mapLeagues'
import { useLeagueDialogs } from './useLeagueDialogs'
import { useLeagueSeasonDialogs } from './useLeagueSeasonDialogs'

const leagueDetailsRoute = getRouteApi('/_app/leagues/$leagueId')

// ViewModel of the league details page. Owns:
//  - server state via React Query: the league with all of its seasons (soft-deleted ones included, so a deleted
//    league stays on the page in its deleted state),
//  - the league action dialogs via useLeagueDialogs (shared with the leagues list),
//  - the season dialogs via useLeagueSeasonDialogs – seasons are managed only here,
//  - one feedback snackbar for both kinds of dialogs, so a new message replaces the previous one.
export const useLeagueDetailsViewModel = () => {
  const { leagueId } = leagueDetailsRoute.useParams()
  const navigate = leagueDetailsRoute.useNavigate()
  const queryClient = useQueryClient()
  const feedback = useFeedbackSnackbar()
  const dialogs = useLeagueDialogs(feedback.show)
  const seasonDialogs = useLeagueSeasonDialogs(leagueId, feedback.show)

  const { data, error, isLoading, isError, isFetching, refetch } = useGetAdminLeagueDetails(leagueId, {
    query: { select: toLeagueDetails, retry: retryUnlessMissing },
  })

  // The API resolves an id regardless of its letter case, but the queries are keyed by the URL – a non-canonical id
  // (e.g. an uppercase link) is replaced, so the invalidation after a change, keyed by the API id, reaches this page.
  // The loaded league moves along, so the canonical page does not load it again.
  useEffect(() => {
    if (data && data.id !== leagueId) {
      queryClient.setQueryData(
        getGetAdminLeagueDetailsQueryKey(data.id),
        queryClient.getQueryData(getGetAdminLeagueDetailsQueryKey(leagueId)),
      )
      void navigate({ params: { leagueId: data.id }, replace: true })
    }
  }, [data, leagueId, navigate, queryClient])

  return {
    league: data,
    // What the league actions and dialogs need to know about the league.
    leagueTarget: data && fromLeagueDetails(data),
    isLoading,
    isNotFound: !data && !!error && isMissingRecord(error),
    // The league cannot be shown at all.
    isLoadError: isError && !data,
    // A background refetch (e.g. after a change) failed – the loaded data stays visible but may be outdated.
    isStale: isError && !!data,
    isFetching,
    retry: () => void refetch(),

    dialogs,
    seasonDialogs,
    feedback,
  }
}
