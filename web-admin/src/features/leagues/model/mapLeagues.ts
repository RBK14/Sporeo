// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { toCount } from '@/shared/utils/toCount'

import {
  type AdminLeagueDetailsResponse,
  type AdminLeagueListItemResponse,
  type PagedResponseOfAdminLeagueListItemResponse,
} from '../api/generated/models'
import {
  type League,
  type LeagueDetails,
  type LeagueDialogTarget,
  type LeaguesPageData,
  type LeagueSeason,
} from './leagues.types'

export const toLeague = (league: AdminLeagueListItemResponse): League => ({
  ...league,
  seasonsCount: toCount(league.seasonsCount),
})

export const mapLeagues = (response: PagedResponseOfAdminLeagueListItemResponse): LeaguesPageData => ({
  leagues: response.items.map(toLeague),
  totalCount: toCount(response.totalCount),
})

export const toLeagueDetails = (league: AdminLeagueDetailsResponse): LeagueDetails => {
  const seasons = league.seasons.map(
    (season): LeagueSeason => ({ ...season, fixturesCount: toCount(season.fixturesCount) }),
  )

  return {
    ...league,
    seasons,
    seasonsCount: seasons.filter((season) => !season.audit.isDeleted).length,
  }
}

// The list item and the details carry the same fields for the dialogs, except where the sport name is.
const toLeagueDialogTarget = (
  league: Pick<
    League,
    'id' | 'name' | 'country' | 'externalProvider' | 'isMonitored' | 'isManuallyEdited' | 'audit' | 'seasonsCount'
  >,
  sportName: string,
): LeagueDialogTarget => ({
  id: league.id,
  name: league.name,
  country: league.country,
  sportName,
  externalProvider: league.externalProvider,
  isMonitored: league.isMonitored,
  isManuallyEdited: league.isManuallyEdited,
  isDeleted: league.audit.isDeleted,
  seasonsCount: league.seasonsCount,
})

export const fromLeagueListItem = (league: League): LeagueDialogTarget => toLeagueDialogTarget(league, league.sportName)

export const fromLeagueDetails = (league: LeagueDetails): LeagueDialogTarget =>
  toLeagueDialogTarget(league, league.sport.name)
