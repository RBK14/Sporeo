// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useGetAdminSportDetails, useGetAdminSports } from '@/features/sports/api/generated/sportsApi'
import { SNACKBAR_ERRORS } from '@/shared/api/apiError'
import { LOOKUP_PAGE_SIZE, LOOKUP_STALE_TIME_MS, type LookupOption, toLookupOptions } from '@/shared/model/lookup'

// Sports offered by the sport filter of the leagues list and the sport picker of the create form. Deleted sports are
// not returned by default – no league can be created under them. A selected sport missing from the list (deleted, or
// beyond the first page) is loaded on its own, so the filter still shows its name.
export const useSportOptions = ({
  isEnabled = true,
  selectedSportId,
}: { isEnabled?: boolean; selectedSportId?: string } = {}): LookupOption[] => {
  const { data: sports } = useGetAdminSports(
    { PageSize: LOOKUP_PAGE_SIZE },
    { query: { enabled: isEnabled, select: toLookupOptions, staleTime: LOOKUP_STALE_TIME_MS, meta: SNACKBAR_ERRORS } },
  )

  const isSelectedListed = !!sports?.some((sport) => sport.id === selectedSportId)

  const { data: selectedSport } = useGetAdminSportDetails(selectedSportId ?? '', {
    query: {
      enabled: isEnabled && !!sports && selectedSportId !== undefined && !isSelectedListed,
      select: ({ id, name }): LookupOption => ({ id, name }),
      staleTime: LOOKUP_STALE_TIME_MS,
    },
  })

  if (!sports) {
    return []
  }

  return selectedSport && !isSelectedListed ? [...sports, selectedSport] : sports
}
