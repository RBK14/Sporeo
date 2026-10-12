import { z } from 'zod'

import { createPagingSearchSchema } from '@/shared/model/pagingSearch'
import { FIXTURE_STATUSES, SYNC_STATES } from '@/shared/model/statuses'

// Fixtures per page offered to the user (the API accepts 1–100).
export const FIXTURES_PAGE_SIZE_OPTIONS: readonly number[] = [10, 25, 50, 100]

export const fixturesSearchDefaults = { page: 1, pageSize: 25 } as const

// The API rejects filter texts (search term, provider name) longer than this.
export const MAX_FILTER_TEXT_LENGTH = 100

// An invalid filter in the URL is dropped instead of breaking the page.
const optional = <T extends z.ZodTypeAny>(schema: T) => schema.optional().catch(undefined)

const filterText = z.string().trim().min(1).max(MAX_FILTER_TEXT_LENGTH)

// A calendar day (yyyy-mm-dd) as produced by a date input; converted to an instant for the API.
const day = z.string().regex(/^\d{4}-\d{2}-\d{2}$/)

// URL search params of the fixtures page: paging and every filter offered by GET /admin/fixtures.
export const fixturesSearchSchema = createPagingSearchSchema(
  FIXTURES_PAGE_SIZE_OPTIONS,
  fixturesSearchDefaults.pageSize,
)
  .extend({
    search: optional(filterText),
    statuses: optional(z.array(z.enum(FIXTURE_STATUSES)).min(1)),
    from: optional(day),
    to: optional(day),
    sportId: optional(z.string().uuid()),
    leagueId: optional(z.string().uuid()),
    seasonId: optional(z.string().uuid()),
    venueId: optional(z.string().uuid()),
    provider: optional(filterText),
    syncStates: optional(z.array(z.enum(SYNC_STATES)).min(1)),
    deleted: optional(z.literal(true)),
  })
  // The API rejects a reversed date range, so its end is dropped like any other invalid filter
  // (yyyy-mm-dd days compare correctly as strings).
  .transform((search) => (search.from && search.to && search.from > search.to ? { ...search, to: undefined } : search))

export type FixturesSearch = z.infer<typeof fixturesSearchSchema>

export type FixturesFilters = Omit<FixturesSearch, 'page' | 'pageSize'>

export const hasActiveFilters = ({ page: _page, pageSize: _pageSize, ...filters }: FixturesSearch): boolean =>
  Object.values(filters).some((value) => value !== undefined)
