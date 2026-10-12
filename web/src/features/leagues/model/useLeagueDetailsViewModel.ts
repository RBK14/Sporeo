import { useEffect } from 'react'
import { getRouteApi } from '@tanstack/react-router'

import { getProblemKind } from '@/shared/api/problemKind'
import { useFeedbackSnackbar } from '@/shared/hooks/useFeedbackSnackbar'

import { useGetAdminLeagueDetails } from '../api/generated/leaguesApi'
import { fromLeagueDetails, toLeagueDetails } from './mapLeagues'
import { useLeagueDialogs } from './useLeagueDialogs'
import { useLeagueSeasonDialogs } from './useLeagueSeasonDialogs'

const leagueDetailsRoute = getRouteApi('/leagues/$leagueId')

// A malformed id in the URL is rejected with 400 – for the user it is the same as a missing league.
const isMissingLeague = (error: Parameters<typeof getProblemKind>[0]) => {
  const kind = getProblemKind(error)
  return kind === 'notFound' || kind === 'validation'
}

// ViewModel of the league details page. Owns:
//  - server state via React Query: the league with all of its seasons (soft-deleted ones included, so a deleted
//    league stays on the page in its deleted state),
//  - the league action dialogs via useLeagueDialogs (shared with the leagues list),
//  - the season dialogs via useLeagueSeasonDialogs – seasons are managed only here,
//  - one feedback snackbar for both kinds of dialogs, so a new message replaces the previous one.
export const useLeagueDetailsViewModel = () => {
  const { leagueId } = leagueDetailsRoute.useParams()
  const navigate = leagueDetailsRoute.useNavigate()
  const feedback = useFeedbackSnackbar()
  const dialogs = useLeagueDialogs(feedback.show)
  const seasonDialogs = useLeagueSeasonDialogs(leagueId, feedback.show)

  const { data, error, isLoading, isError, isFetching, refetch } = useGetAdminLeagueDetails(leagueId, {
    query: {
      select: toLeagueDetails,
      // A missing league will not appear on retry – show the not-found state right away.
      retry: (failureCount, error) => !isMissingLeague(error) && failureCount < 3,
    },
  })

  // The API resolves an id regardless of its letter case, but the queries are keyed by the URL – a non-canonical id
  // (e.g. an uppercase link) is replaced, so the invalidation after a change, keyed by the API id, reaches this page.
  useEffect(() => {
    if (data && data.id !== leagueId) {
      void navigate({ params: { leagueId: data.id }, replace: true })
    }
  }, [data, leagueId, navigate])

  return {
    league: data,
    // What the league actions and dialogs need to know about the league.
    leagueTarget: data && fromLeagueDetails(data),
    isLoading,
    isNotFound: !data && !!error && isMissingLeague(error),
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
