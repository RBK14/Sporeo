// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

// View types of the sports pages. Sports are used as returned by the API, with their counts normalized in mapSports.
import { type AdminLeagueListItemResponse } from '@/features/leagues/api/generated/models'

import { type AdminSportListItemResponse } from '../api/generated/models'

export interface Sport extends Omit<AdminSportListItemResponse, 'leaguesCount' | 'monitoredLeaguesCount'> {
  leaguesCount: number
  monitoredLeaguesCount: number
}

export interface SportsPageData {
  sports: Sport[]
  // Number of sports matching the filters across all pages.
  totalCount: number
}

export type SportDialogKind = 'edit' | 'delete'

// The dialog opened for a sport.
export interface SportDialog {
  kind: SportDialogKind
  sport: Sport
}

// A league in the leagues card of the sport details page, with its count normalized in mapSportLeagues.
export interface SportLeague extends Omit<AdminLeagueListItemResponse, 'seasonsCount'> {
  seasonsCount: number
}

export interface SportLeaguesPageData {
  leagues: SportLeague[]
  // Number of leagues of the sport across all pages.
  totalCount: number
}
