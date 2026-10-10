import { z } from 'zod'

// Sports per page offered to the user (the API accepts 1–100).
export const CATALOG_PAGE_SIZE_OPTIONS: readonly number[] = [5, 10, 25, 50]

export const catalogSearchDefaults = { page: 1, pageSize: 10 } as const

// The API binds PageNumber as a 32-bit integer and rejects anything larger.
const MAX_PAGE_NUMBER = 2_147_483_647

// URL search params of the catalog page. Invalid values (e.g. ?page=abc) fall back to the defaults.
export const catalogSearchSchema = z.object({
  page: z.number().int().min(1).max(MAX_PAGE_NUMBER).default(catalogSearchDefaults.page).catch(catalogSearchDefaults.page),
  pageSize: z
    .number()
    .refine((pageSize) => CATALOG_PAGE_SIZE_OPTIONS.includes(pageSize))
    .default(catalogSearchDefaults.pageSize)
    .catch(catalogSearchDefaults.pageSize),
})

export type CatalogSearch = z.infer<typeof catalogSearchSchema>
