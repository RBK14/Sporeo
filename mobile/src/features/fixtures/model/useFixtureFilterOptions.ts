// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useGetActiveLeagues } from '@/features/leagues/api/generated/leaguesApi'
import { type ActiveLeagueResponse } from '@/features/leagues/api/generated/models'
import { useGetActiveSports } from '@/features/sports/api/generated/sportsApi'
import { type ActiveSportResponse } from '@/features/sports/api/generated/models'
import { SNACKBAR_ERRORS } from '@/shared/api/apiError'
import { type ChipOption } from '@/shared/components/ChipSelect'

// Sports and leagues change rarely.
const LOOKUP_STALE_TIME_MS = 5 * 60_000

const toOptions = (items: (ActiveSportResponse | ActiveLeagueResponse)[]): ChipOption[] =>
  items.map(({ id, name }) => ({ value: id, label: name }))

// Options for the sport and league filters; leagues load once a sport is picked. The filters have no room for an
// error, so a failure goes to the snackbar.
export function useFixtureFilterOptions(sportId: string | null) {
  const sports = useGetActiveSports({
    query: { staleTime: LOOKUP_STALE_TIME_MS, select: toOptions, meta: SNACKBAR_ERRORS },
  })
  const leagues = useGetActiveLeagues(
    { SportId: sportId ?? undefined },
    {
      query: { enabled: sportId !== null, staleTime: LOOKUP_STALE_TIME_MS, select: toOptions, meta: SNACKBAR_ERRORS },
    },
  )

  return {
    sportOptions: sports.data ?? [],
    leagueOptions: sportId ? (leagues.data ?? []) : [],
  }
}
