// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { z } from 'zod'

import { filterTextSchema, optionalFilter } from '@/shared/model/filterSearch'
import { createPagingSearchSchema } from '@/shared/model/pagingSearch'
import { FIXTURE_STATUSES, SYNC_STATES } from '@/shared/model/statuses'

// Fixtures per page offered to the user (the API accepts 1–100).
export const FIXTURES_PAGE_SIZE_OPTIONS: readonly number[] = [10, 25, 50, 100]

export const fixturesSearchDefaults = { page: 1, pageSize: 25 } as const

// A calendar day (yyyy-mm-dd) as produced by a date input; converted to an instant for the API.
const day = z.string().regex(/^\d{4}-\d{2}-\d{2}$/)

// URL search params of the fixtures page: paging and every filter offered by GET /admin/fixtures.
export const fixturesSearchSchema = createPagingSearchSchema(
  FIXTURES_PAGE_SIZE_OPTIONS,
  fixturesSearchDefaults.pageSize,
)
  .extend({
    search: optionalFilter(filterTextSchema),
    statuses: optionalFilter(z.array(z.enum(FIXTURE_STATUSES)).min(1)),
    from: optionalFilter(day),
    to: optionalFilter(day),
    sportId: optionalFilter(z.guid()),
    leagueId: optionalFilter(z.guid()),
    seasonId: optionalFilter(z.guid()),
    venueId: optionalFilter(z.guid()),
    provider: optionalFilter(filterTextSchema),
    syncStates: optionalFilter(z.array(z.enum(SYNC_STATES)).min(1)),
    deleted: optionalFilter(z.literal(true)),
  })
  // The API rejects a reversed date range, so its end is dropped like any other invalid filter
  // (yyyy-mm-dd days compare correctly as strings).
  .transform((search) => (search.from && search.to && search.from > search.to ? { ...search, to: undefined } : search))

export type FixturesSearch = z.infer<typeof fixturesSearchSchema>

export type FixturesFilters = Omit<FixturesSearch, 'page' | 'pageSize'>
