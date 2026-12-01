// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useQueryClient } from '@tanstack/react-query'

import { getGetCatalogQueryKey } from '@/features/catalogs/api/generated/catalogsApi'
import { getGetAdminDashboardQueryKey } from '@/features/dashboard/api/generated/dashboardApi'
import { getGetAdminFixturesQueryKey } from '@/features/fixtures/api/generated/fixturesApi'
import { getGetAdminLeaguesQueryKey } from '@/features/leagues/api/generated/leaguesApi'
import { invalidateByPath } from '@/shared/api/invalidateByPath'

import { getGetAdminSportDetailsQueryKey, getGetAdminSportsQueryKey } from '../api/generated/sportsApi'

// Everything that shows a sport after it has been changed. The sports list and the sport's details are awaited, so
// the dialog closes on the new state. The name also appears in leagues, fixtures, the dashboard and the catalog, and
// a deletion cascades to leagues, seasons and fixtures – those are refreshed in the background (only the active
// queries right away, the others when shown again). A newly created sport has no details loaded yet, so it is called
// without the id.
export const useInvalidateSportQueries = () => {
  const queryClient = useQueryClient()

  return (sportId?: string) => {
    void invalidateByPath(queryClient, getGetAdminLeaguesQueryKey()[0])
    void invalidateByPath(queryClient, getGetAdminFixturesQueryKey()[0])
    void queryClient.invalidateQueries({ queryKey: getGetAdminDashboardQueryKey() })
    void queryClient.invalidateQueries({ queryKey: getGetCatalogQueryKey() })

    return Promise.all([
      queryClient.invalidateQueries({ queryKey: getGetAdminSportsQueryKey() }),
      sportId !== undefined && queryClient.invalidateQueries({ queryKey: getGetAdminSportDetailsQueryKey(sportId) }),
    ])
  }
}
