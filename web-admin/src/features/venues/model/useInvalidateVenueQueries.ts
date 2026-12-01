// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useQueryClient } from '@tanstack/react-query'

import { getGetAdminDashboardQueryKey } from '@/features/dashboard/api/generated/dashboardApi'
import { getGetAdminFixturesQueryKey } from '@/features/fixtures/api/generated/fixturesApi'
import { invalidateByPath } from '@/shared/api/invalidateByPath'

import { getGetAdminVenueDetailsQueryKey, getGetAdminVenuesQueryKey } from '../api/generated/venuesApi'

// Everything that shows a venue after it has been changed. The venues list and the venue's details are awaited, so
// the dialog closes on the new state (the venue pickers of the fixtures pages read the same list). Fixtures show its
// name, address and coordinates and the dashboard counts venues needing review – those are refreshed in the
// background. A newly created venue has no details loaded yet, so it is called without the id.
export const useInvalidateVenueQueries = () => {
  const queryClient = useQueryClient()

  return (venueId?: string) => {
    void invalidateByPath(queryClient, getGetAdminFixturesQueryKey()[0])
    void queryClient.invalidateQueries({ queryKey: getGetAdminDashboardQueryKey() })

    return Promise.all([
      queryClient.invalidateQueries({ queryKey: getGetAdminVenuesQueryKey() }),
      venueId !== undefined && queryClient.invalidateQueries({ queryKey: getGetAdminVenueDetailsQueryKey(venueId) }),
    ])
  }
}
