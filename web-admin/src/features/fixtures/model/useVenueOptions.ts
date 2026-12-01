// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { keepPreviousData } from '@tanstack/react-query'

import { useGetAdminVenues } from '@/features/venues/api/generated/venuesApi'
import { SNACKBAR_ERRORS } from '@/shared/api/apiError'
import { useDebouncedValue } from '@/shared/hooks/useDebouncedValue'
import { MAX_FILTER_TEXT_LENGTH } from '@/shared/model/filterSearch'
import { LOOKUP_STALE_TIME_MS } from '@/shared/model/lookup'

import { type VenueOption } from './venueOption'

// There can be many venues, so the picker searches the API instead of loading them all.
const VENUE_OPTIONS_LIMIT = 20
const SEARCH_DEBOUNCE_MS = 300

// Venues matching the text typed into a venue picker. Loaded only once the picker has been opened (isEnabled).
export const useVenueOptions = (inputText: string, isEnabled: boolean) => {
  const searchTerm = useDebouncedValue(inputText.trim().slice(0, MAX_FILTER_TEXT_LENGTH), SEARCH_DEBOUNCE_MS)

  const { data, isFetching } = useGetAdminVenues(
    { SearchTerm: searchTerm || undefined, PageSize: VENUE_OPTIONS_LIMIT },
    {
      query: {
        enabled: isEnabled,
        select: (response): VenueOption[] => response.items.map(({ id, name, city }) => ({ id, name, city })),
        placeholderData: keepPreviousData,
        staleTime: LOOKUP_STALE_TIME_MS,
        meta: SNACKBAR_ERRORS,
      },
    },
  )

  return { venueOptions: data ?? [], isLoading: isFetching }
}
