// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { toCount } from '@/shared/utils/toCount'

import {
  type AdminSportDetailsResponse,
  type AdminSportListItemResponse,
  type PagedResponseOfAdminSportListItemResponse,
} from '../api/generated/models'
import { type Sport, type SportsPageData } from './sports.types'

// The list item and the details carry the same fields, so both become a Sport.
export const toSport = (sport: AdminSportListItemResponse | AdminSportDetailsResponse): Sport => ({
  ...sport,
  leaguesCount: toCount(sport.leaguesCount),
  monitoredLeaguesCount: toCount(sport.monitoredLeaguesCount),
})

export const mapSports = (response: PagedResponseOfAdminSportListItemResponse): SportsPageData => ({
  sports: response.items.map(toSport),
  totalCount: toCount(response.totalCount),
})
