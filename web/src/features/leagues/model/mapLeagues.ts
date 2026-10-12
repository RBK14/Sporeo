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

export const fromLeagueListItem = (league: League): LeagueDialogTarget => ({
  id: league.id,
  name: league.name,
  country: league.country,
  sportName: league.sportName,
  externalProvider: league.externalProvider,
  isMonitored: league.isMonitored,
  isManuallyEdited: league.isManuallyEdited,
  isDeleted: league.audit.isDeleted,
  seasonsCount: league.seasonsCount,
})

export const fromLeagueDetails = (league: LeagueDetails): LeagueDialogTarget => ({
  id: league.id,
  name: league.name,
  country: league.country,
  sportName: league.sport.name,
  externalProvider: league.externalProvider,
  isMonitored: league.isMonitored,
  isManuallyEdited: league.isManuallyEdited,
  isDeleted: league.audit.isDeleted,
  seasonsCount: league.seasonsCount,
})
