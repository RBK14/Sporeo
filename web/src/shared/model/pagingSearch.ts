import { z } from 'zod'

// The API binds PageNumber as a 32-bit integer and rejects anything larger.
const MAX_PAGE_NUMBER = 2_147_483_647

// URL search params for server-side paging. Invalid values (e.g. ?page=abc) fall back to the defaults.
export const createPagingSearchSchema = (pageSizeOptions: readonly number[], defaultPageSize: number) =>
  z.object({
    page: z.number().int().min(1).max(MAX_PAGE_NUMBER).default(1).catch(1),
    pageSize: z
      .number()
      .refine((pageSize) => pageSizeOptions.includes(pageSize))
      .default(defaultPageSize)
      .catch(defaultPageSize),
  })
