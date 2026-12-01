// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { createRefreshCallbacks } from '@/shared/api/mutationRefresh'

import { type RetryVenueGeocodingRequest } from '../api/generated/models'
import { useInvalidateVenueQueries } from './useInvalidateVenueQueries'

// Refresh policy of every venue mutation (create, edit, location, commands): the venues list and the venue's
// details are reloaded before the dialog closes. A venue being created has no id yet.
export const useVenueMutationCallbacks = () => {
  const invalidateVenue = useInvalidateVenueQueries()

  // The request body (data) is irrelevant here, but typed so the callbacks fit every venue mutation.
  return createRefreshCallbacks(({ venueId }: { venueId?: string; data?: unknown }) => invalidateVenue(venueId))
}

// The same policy for the geocoding retry, which is sent for a list of venues – the dialogs send one.
export const useVenueGeocodingRetryCallbacks = () => {
  const invalidateVenue = useInvalidateVenueQueries()

  return createRefreshCallbacks(({ data }: { data: RetryVenueGeocodingRequest }) => invalidateVenue(data.venueIds[0]))
}
