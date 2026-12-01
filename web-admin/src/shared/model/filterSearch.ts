// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { z } from 'zod'

// The API rejects filter texts (search term, provider name) longer than this.
export const MAX_FILTER_TEXT_LENGTH = 100

// An invalid filter in the URL is dropped instead of breaking the page.
export const optionalFilter = <T extends z.ZodTypeAny>(schema: T) => schema.optional().catch(undefined)

// A text filter as typed by the user; blank text is no filter.
export const filterTextSchema = z.string().trim().min(1).max(MAX_FILTER_TEXT_LENGTH)

// Whether any filter of a list page is set – paging does not count.
export const hasActiveFilters = <T extends { page: number; pageSize: number }>({
  page: _page,
  pageSize: _pageSize,
  ...filters
}: T): boolean => Object.values(filters).some((value) => value !== undefined)
