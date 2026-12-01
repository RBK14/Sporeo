// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type z } from 'zod'

import { createPagingSearchSchema } from '@/shared/model/pagingSearch'

// Sports per page offered to the user (the API accepts 1–100).
export const CATALOG_PAGE_SIZE_OPTIONS: readonly number[] = [5, 10, 25, 50]

export const catalogSearchDefaults = { page: 1, pageSize: 10 } as const

export const catalogSearchSchema = createPagingSearchSchema(CATALOG_PAGE_SIZE_OPTIONS, catalogSearchDefaults.pageSize)

export type CatalogSearch = z.infer<typeof catalogSearchSchema>
