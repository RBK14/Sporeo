// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { z } from 'zod'

import { filterTextSchema, optionalFilter } from '@/shared/model/filterSearch'
import { createPagingSearchSchema } from '@/shared/model/pagingSearch'

// Sports per page offered to the user (the API accepts 1–100).
export const SPORTS_PAGE_SIZE_OPTIONS: readonly number[] = [10, 25, 50, 100]

export const sportsSearchDefaults = { page: 1, pageSize: 25 } as const

// URL search params of the sports page: paging and every filter offered by GET /admin/sports.
export const sportsSearchSchema = createPagingSearchSchema(SPORTS_PAGE_SIZE_OPTIONS, sportsSearchDefaults.pageSize).extend({
  search: optionalFilter(filterTextSchema),
  provider: optionalFilter(filterTextSchema),
  deleted: optionalFilter(z.literal(true)),
})

export type SportsSearch = z.infer<typeof sportsSearchSchema>

export type SportsFilters = Omit<SportsSearch, 'page' | 'pageSize'>
