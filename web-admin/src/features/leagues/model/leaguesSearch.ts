// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { z } from 'zod'

import { filterTextSchema, optionalFilter } from '@/shared/model/filterSearch'
import { createPagingSearchSchema } from '@/shared/model/pagingSearch'

// Leagues per page offered to the user (the API accepts 1–100).
export const LEAGUES_PAGE_SIZE_OPTIONS: readonly number[] = [10, 25, 50, 100]

export const leaguesSearchDefaults = { page: 1, pageSize: 25 } as const

// URL search params of the leagues page: paging and every filter offered by GET /admin/leagues.
export const leaguesSearchSchema = createPagingSearchSchema(LEAGUES_PAGE_SIZE_OPTIONS, leaguesSearchDefaults.pageSize).extend({
  search: optionalFilter(filterTextSchema),
  sportId: optionalFilter(z.guid()),
  // Both values filter, so the select offers "yes" and "no" besides "all".
  monitored: optionalFilter(z.boolean()),
  manual: optionalFilter(z.literal(true)),
  provider: optionalFilter(filterTextSchema),
  deleted: optionalFilter(z.literal(true)),
})

export type LeaguesSearch = z.infer<typeof leaguesSearchSchema>

export type LeaguesFilters = Omit<LeaguesSearch, 'page' | 'pageSize'>
