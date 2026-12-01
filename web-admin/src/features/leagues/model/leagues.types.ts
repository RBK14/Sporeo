// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

// View types of the leagues pages. Leagues are used as returned by the API, with their counts normalized in mapLeagues.
import { type ExternalProviderResponse } from '@/shared/api/generated/models'

import {
  type AdminLeagueDetailsResponse,
  type AdminLeagueListItemResponse,
  type AdminLeagueSeasonResponse,
} from '../api/generated/models'

export interface League extends Omit<AdminLeagueListItemResponse, 'seasonsCount'> {
  seasonsCount: number
}

export interface LeaguesPageData {
  leagues: League[]
  // Number of leagues matching the filters across all pages.
  totalCount: number
}

export interface LeagueSeason extends Omit<AdminLeagueSeasonResponse, 'fixturesCount'> {
  fixturesCount: number
}

export interface LeagueDetails extends Omit<AdminLeagueDetailsResponse, 'seasons'> {
  // Current season first, deleted ones included.
  seasons: LeagueSeason[]
  // Number of non-deleted seasons, as counted by the leagues list.
  seasonsCount: number
}

// Commands confirmed in a dialog and sent without a body.
export type LeagueCommand = 'monitor' | 'unmonitor' | 'unlock' | 'delete'

export type LeagueDialogKind = 'edit' | LeagueCommand

// What the dialogs and the action rules need to know about a league – available both on a list row and on the
// details page.
export interface LeagueDialogTarget {
  id: string
  name: string
  country: string | null
  sportName: string
  externalProvider: ExternalProviderResponse | null
  isMonitored: boolean
  isManuallyEdited: boolean
  isDeleted: boolean
  seasonsCount: number
}

// The dialog opened for a league.
export interface LeagueDialog {
  kind: LeagueDialogKind
  league: LeagueDialogTarget
}

// Commands on a season of the league details page, confirmed in a dialog.
export type SeasonCommand = 'setCurrent' | 'delete'

// The season dialog opened on the league details page.
export interface SeasonDialog {
  kind: SeasonCommand
  season: LeagueSeason
}
