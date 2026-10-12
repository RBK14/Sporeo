import { getRouteApi } from '@tanstack/react-router'

import { getProblemKind } from '@/shared/api/problemKind'

import { useGetAdminLeagueDetails } from '../api/generated/leaguesApi'
import { toLeagueDetails } from './mapLeagues'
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
//  - the season dialogs via useLeagueSeasonDialogs – seasons are managed only here.
export const useLeagueDetailsViewModel = () => {
  const { leagueId } = leagueDetailsRoute.useParams()
  const dialogs = useLeagueDialogs()
  const seasonDialogs = useLeagueSeasonDialogs(leagueId)

  const { data, error, isLoading, isError, isFetching, refetch } = useGetAdminLeagueDetails(leagueId, {
    query: {
      select: toLeagueDetails,
      // A missing league will not appear on retry – show the not-found state right away.
      retry: (failureCount, error) => !isMissingLeague(error) && failureCount < 3,
    },
  })

  return {
    league: data,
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
  }
}
