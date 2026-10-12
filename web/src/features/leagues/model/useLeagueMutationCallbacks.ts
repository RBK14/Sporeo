import { type AxiosError } from 'axios'

import { getProblemKind, type ProblemKind } from '@/shared/api/problemKind'

import { useInvalidateLeagueQueries } from './useInvalidateLeagueQueries'

// The league was changed or removed meanwhile – reload it, so the view shows why the change failed.
const RELOAD_ON_PROBLEMS: readonly ProblemKind[] = ['conflict', 'notFound']

// Refresh policy shared by every league mutation (create, edit, commands). A success stays pending until the leagues
// list and the league's details are reloaded, so neither shows its old state after the dialog closes.
export const useLeagueMutationCallbacks = () => {
  const invalidateLeague = useInvalidateLeagueQueries()

  // A league being created has no id yet.
  return (onCompleted: () => void) => ({
    onSuccess: async (_: unknown, { leagueId }: { leagueId?: string }) => {
      await invalidateLeague(leagueId)
      onCompleted()
    },
    onError: (error: AxiosError, { leagueId }: { leagueId?: string }) => {
      if (RELOAD_ON_PROBLEMS.includes(getProblemKind(error))) {
        void invalidateLeague(leagueId)
      }
    },
  })
}

// The same policy for the season mutations of a league's details page – a season belongs to the league, whose
// details list it and whose list item shows its current season and number of seasons.
export const useSeasonMutationCallbacks = (leagueId: string) => {
  const invalidateLeague = useInvalidateLeagueQueries()

  return (onCompleted: () => void) => ({
    onSuccess: async () => {
      await invalidateLeague(leagueId)
      onCompleted()
    },
    onError: (error: AxiosError) => {
      if (RELOAD_ON_PROBLEMS.includes(getProblemKind(error))) {
        void invalidateLeague(leagueId)
      }
    },
  })
}
