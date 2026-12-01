// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useQueryClient } from '@tanstack/react-query'

import { getGetCatalogQueryKey } from '@/features/catalogs/api/generated/catalogsApi'
import { getGetAdminDashboardQueryKey } from '@/features/dashboard/api/generated/dashboardApi'
import { getGetAdminFixturesQueryKey } from '@/features/fixtures/api/generated/fixturesApi'
import { getGetAdminSportsQueryKey } from '@/features/sports/api/generated/sportsApi'
import { invalidateByPath } from '@/shared/api/invalidateByPath'

import { getGetAdminLeagueDetailsQueryKey, getGetAdminLeaguesQueryKey } from '../api/generated/leaguesApi'

// Everything that shows a league (or its seasons) after it has been changed. The leagues list and the league's
// details are awaited, so the dialog closes on the new state. The sports show league counts, fixtures show league
// and season names, the dashboard counts leagues and seasons and the catalog shows monitoring – and a deletion
// cascades to seasons and fixtures; those are refreshed in the background (only the active queries right away, the
// others when shown again). A newly created league has no details loaded yet, so it is called without the id.
export const useInvalidateLeagueQueries = () => {
  const queryClient = useQueryClient()

  return (leagueId?: string) => {
    void invalidateByPath(queryClient, getGetAdminSportsQueryKey()[0])
    void invalidateByPath(queryClient, getGetAdminFixturesQueryKey()[0])
    void queryClient.invalidateQueries({ queryKey: getGetAdminDashboardQueryKey() })
    void queryClient.invalidateQueries({ queryKey: getGetCatalogQueryKey() })

    return Promise.all([
      queryClient.invalidateQueries({ queryKey: getGetAdminLeaguesQueryKey() }),
      leagueId !== undefined && queryClient.invalidateQueries({ queryKey: getGetAdminLeagueDetailsQueryKey(leagueId) }),
    ])
  }
}
