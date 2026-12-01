// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type PagedResponseOfAdminLeagueListItemResponse } from '@/features/leagues/api/generated/models'
import { toCount } from '@/shared/utils/toCount'

import { type SportLeague, type SportLeaguesPageData } from './sports.types'

export const mapSportLeagues = (response: PagedResponseOfAdminLeagueListItemResponse): SportLeaguesPageData => ({
  leagues: response.items.map(
    (league): SportLeague => ({ ...league, seasonsCount: toCount(league.seasonsCount) }),
  ),
  totalCount: toCount(response.totalCount),
})
