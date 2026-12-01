// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { z } from 'zod'

import { filterTextSchema, optionalFilter } from '@/shared/model/filterSearch'
import { createPagingSearchSchema } from '@/shared/model/pagingSearch'
import { GEOCODING_STATUSES, type GeocodingStatus } from '@/shared/model/statuses'

// Venues per page offered to the user (the API accepts 1–100).
export const VENUES_PAGE_SIZE_OPTIONS: readonly number[] = [10, 25, 50, 100]

export const venuesSearchDefaults = { page: 1, pageSize: 25 } as const

// Venues needing review, as counted by the dashboard (DashboardAdminReadStore: `Latitude IS NULL OR GeocodingStatus
// <> Resolved`). The API has no such filter, so the rule is restated as geocoding statuses – this relies on the Venue
// invariant that it has coordinates exactly when its geocoding is resolved. Keep both in sync when either changes.
export const NEEDS_REVIEW_STATUSES: readonly GeocodingStatus[] = ['Pending', 'NotFound', 'Failed']

// URL search params of the venues page: paging and every filter offered by GET /admin/venues.
export const venuesSearchSchema = createPagingSearchSchema(VENUES_PAGE_SIZE_OPTIONS, venuesSearchDefaults.pageSize).extend({
  search: optionalFilter(filterTextSchema),
  country: optionalFilter(filterTextSchema),
  city: optionalFilter(filterTextSchema),
  // Both values filter, so the select offers "with" and "without" besides "all".
  coordinates: optionalFilter(z.boolean()),
  geocoding: optionalFilter(z.array(z.enum(GEOCODING_STATUSES)).min(1)),
  manual: optionalFilter(z.literal(true)),
  deleted: optionalFilter(z.literal(true)),
})

export type VenuesSearch = z.infer<typeof venuesSearchSchema>

export type VenuesFilters = Omit<VenuesSearch, 'page' | 'pageSize'>

// Whether the geocoding filter selects exactly the venues needing review.
export const isNeedsReviewFilter = (geocoding: readonly GeocodingStatus[] | undefined): boolean =>
  geocoding !== undefined &&
  geocoding.length === NEEDS_REVIEW_STATUSES.length &&
  NEEDS_REVIEW_STATUSES.every((status) => geocoding.includes(status))
