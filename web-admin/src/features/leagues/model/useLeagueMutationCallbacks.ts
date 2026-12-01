// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { createRefreshCallbacks } from '@/shared/api/mutationRefresh'

import { useInvalidateLeagueQueries } from './useInvalidateLeagueQueries'

// Refresh policy of every league mutation (create, edit, commands): the leagues list and the league's details are
// reloaded before the dialog closes. A league being created has no id yet.
export const useLeagueMutationCallbacks = () => {
  const invalidateLeague = useInvalidateLeagueQueries()

  return createRefreshCallbacks(({ leagueId }: { leagueId?: string }) => invalidateLeague(leagueId))
}

// The same policy for the season mutations of a league's details page – a season belongs to the league, whose
// details list it and whose list item shows its current season and number of seasons.
export const useSeasonMutationCallbacks = (leagueId: string) => {
  const invalidateLeague = useInvalidateLeagueQueries()

  return createRefreshCallbacks(() => invalidateLeague(leagueId))
}
