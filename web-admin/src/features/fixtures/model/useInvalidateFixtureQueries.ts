// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useQueryClient } from '@tanstack/react-query'

import { getGetAdminDashboardQueryKey } from '@/features/dashboard/api/generated/dashboardApi'

import { getGetAdminFixtureDetailsQueryKey, getGetAdminFixturesQueryKey } from '../api/generated/fixturesApi'

// Everything that shows a fixture after it has been changed: every fixtures page, its details and the dashboard.
// A newly created fixture has no details loaded yet, so it is called without the id.
export const useInvalidateFixtureQueries = () => {
  const queryClient = useQueryClient()

  return (fixtureId?: string) =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: getGetAdminFixturesQueryKey() }),
      fixtureId !== undefined &&
        queryClient.invalidateQueries({ queryKey: getGetAdminFixtureDetailsQueryKey(fixtureId) }),
      queryClient.invalidateQueries({ queryKey: getGetAdminDashboardQueryKey() }),
    ])
}
