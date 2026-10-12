import { z } from 'zod'

import { createPagingSearchSchema } from '@/shared/model/pagingSearch'

// Sports per page offered to the user (the API accepts 1–100).
export const SPORTS_PAGE_SIZE_OPTIONS: readonly number[] = [10, 25, 50, 100]

export const sportsSearchDefaults = { page: 1, pageSize: 25 } as const

// The API rejects filter texts (search term, provider name) longer than this.
export const MAX_FILTER_TEXT_LENGTH = 100

// An invalid filter in the URL is dropped instead of breaking the page.
const optional = <T extends z.ZodTypeAny>(schema: T) => schema.optional().catch(undefined)

const filterText = z.string().trim().min(1).max(MAX_FILTER_TEXT_LENGTH)

// URL search params of the sports page: paging and every filter offered by GET /admin/sports.
export const sportsSearchSchema = createPagingSearchSchema(SPORTS_PAGE_SIZE_OPTIONS, sportsSearchDefaults.pageSize).extend({
  search: optional(filterText),
  provider: optional(filterText),
  deleted: optional(z.literal(true)),
})

export type SportsSearch = z.infer<typeof sportsSearchSchema>

export type SportsFilters = Omit<SportsSearch, 'page' | 'pageSize'>

export const hasActiveFilters = ({ page: _page, pageSize: _pageSize, ...filters }: SportsSearch): boolean =>
  Object.values(filters).some((value) => value !== undefined)
