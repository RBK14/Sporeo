// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type LeagueDialogKind, type LeagueDialogTarget, type LeagueSeason } from './leagues.types'

// Availability of the admin actions as documented by the Leagues and Seasons API. The API stays the authority – a
// league changed meanwhile is rejected with 409 and handled as a conflict.

// Deleted leagues cannot be changed.
export const canEditLeague = (league: LeagueDialogTarget): boolean => !league.isDeleted

// Only provider leagues can be monitored – a manually created league has nothing to synchronize.
export const canMonitorLeague = (league: LeagueDialogTarget): boolean =>
  !league.isDeleted && !league.isMonitored && league.externalProvider !== null

export const canUnmonitorLeague = (league: LeagueDialogTarget): boolean => !league.isDeleted && league.isMonitored

// Only provider leagues locked by a manual edit can return to synchronization.
export const canUnlockLeague = (league: LeagueDialogTarget): boolean =>
  !league.isDeleted && league.isManuallyEdited && league.externalProvider !== null

export const canDeleteLeague = (league: LeagueDialogTarget): boolean => !league.isDeleted

export const canRunLeagueAction = (action: LeagueDialogKind, league: LeagueDialogTarget): boolean => {
  switch (action) {
    case 'edit':
      return canEditLeague(league)
    case 'monitor':
      return canMonitorLeague(league)
    case 'unmonitor':
      return canUnmonitorLeague(league)
    case 'unlock':
      return canUnlockLeague(league)
    case 'delete':
      return canDeleteLeague(league)
  }
}

// Seasons are added to and changed in a league that is not deleted.
export const canManageSeasons = (league: LeagueDialogTarget): boolean => !league.isDeleted

export const canSetCurrentSeason = (season: LeagueSeason): boolean => !season.audit.isDeleted && !season.isCurrent

export const canDeleteSeason = (season: LeagueSeason): boolean => !season.audit.isDeleted
