import { useEffect } from 'react'
import { getRouteApi } from '@tanstack/react-router'
import { keepPreviousData } from '@tanstack/react-query'

import { useGetAdminLeagues } from '@/features/leagues/api/generated/leaguesApi'
import { getProblemKind } from '@/shared/api/problemKind'
import { useFeedbackSnackbar } from '@/shared/hooks/useFeedbackSnackbar'

import { useGetAdminSportDetails } from '../api/generated/sportsApi'
import { mapSportLeagues } from './mapSportLeagues'
import { toSport } from './mapSports'
import { SPORT_LEAGUES_PAGE_SIZE } from './sportDetailsSearch'
import { useSportDialogs } from './useSportDialogs'

const sportDetailsRoute = getRouteApi('/sports/$sportId')

// A malformed id in the URL is rejected with 400 – for the user it is the same as a missing sport.
const isMissingSport = (error: Parameters<typeof getProblemKind>[0]) => {
  const kind = getProblemKind(error)
  return kind === 'notFound' || kind === 'validation'
}

// ViewModel of the sport details page. Owns:
//  - server state via React Query: the sport (soft-deleted sports included, so a deleted sport stays on the page in
//    its deleted state) and one page of its leagues,
//  - the page of the leagues card via URL search params,
//  - the rename and delete dialogs via useSportDialogs (shared with the sports list) and their success messages via
//    useFeedbackSnackbar.
export const useSportDetailsViewModel = () => {
  const { sportId } = sportDetailsRoute.useParams()
  const { leaguesPage } = sportDetailsRoute.useSearch()
  const navigate = sportDetailsRoute.useNavigate()
  const feedback = useFeedbackSnackbar()
  const dialogs = useSportDialogs(feedback.show)

  const { data, error, isLoading, isError, isFetching, refetch } = useGetAdminSportDetails(sportId, {
    query: {
      select: toSport,
      // A missing sport will not appear on retry – show the not-found state right away.
      retry: (failureCount, error) => !isMissingSport(error) && failureCount < 3,
    },
  })

  // The API resolves an id regardless of its letter case, but the queries are keyed by the URL – a non-canonical id
  // (e.g. an uppercase link) is replaced, so the invalidation after a change, keyed by the API id, reaches this page.
  useEffect(() => {
    if (data && data.id !== sportId) {
      void navigate({ params: { sportId: data.id }, search: (prev) => prev, replace: true })
    }
  }, [data, sportId, navigate])

  const leagues = useGetAdminLeagues(
    {
      SportId: sportId,
      PageNumber: leaguesPage,
      PageSize: SPORT_LEAGUES_PAGE_SIZE,
      // Deleting a sport deletes its leagues – a deleted sport would otherwise show none.
      IncludeDeleted: data?.audit.isDeleted,
    },
    { query: { enabled: !!data, select: mapSportLeagues, placeholderData: keepPreviousData } },
  )

  const lastLeaguesPage = leagues.data
    ? Math.max(1, Math.ceil(leagues.data.totalCount / SPORT_LEAGUES_PAGE_SIZE))
    : undefined

  // A page beyond the end (stale link, last league of a page deleted) is replaced with the last one.
  useEffect(() => {
    if (lastLeaguesPage !== undefined && !leagues.isPlaceholderData && leaguesPage > lastLeaguesPage) {
      void navigate({ search: { leaguesPage: lastLeaguesPage }, replace: true })
    }
  }, [lastLeaguesPage, leagues.isPlaceholderData, leaguesPage, navigate])

  return {
    sport: data,
    isLoading,
    isNotFound: !data && !!error && isMissingSport(error),
    // The sport cannot be shown at all.
    isLoadError: isError && !data,
    // A background refetch (e.g. after a change) failed – the loaded data stays visible but may be outdated.
    isStale: isError && !!data,
    isFetching,
    retry: () => void refetch(),

    leagues: leagues.data,
    leaguesPage,
    isLeaguesLoading: leagues.isLoading,
    // The requested page cannot be shown (previous page data is only a placeholder while the next page loads).
    isLeaguesError: leagues.isError && (!leagues.data || leagues.isPlaceholderData),
    isLeaguesFetching: leagues.isFetching,
    retryLeagues: () => void leagues.refetch(),
    changeLeaguesPage: (page: number) => void navigate({ search: { leaguesPage: page } }),

    dialogs,
    feedback,
  }
}
