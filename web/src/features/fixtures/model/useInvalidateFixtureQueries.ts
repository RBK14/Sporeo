import { useQueryClient } from '@tanstack/react-query'

import { getGetAdminDashboardQueryKey } from '@/features/dashboard/api/generated/dashboardApi'

import { getGetAdminFixtureDetailsQueryKey, getGetAdminFixturesQueryKey } from '../api/generated/fixturesApi'

// Everything that shows a fixture after it has been changed: every fixtures page, its details and the dashboard.
export const useInvalidateFixtureQueries = () => {
  const queryClient = useQueryClient()

  return (fixtureId: string) =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: getGetAdminFixturesQueryKey() }),
      queryClient.invalidateQueries({ queryKey: getGetAdminFixtureDetailsQueryKey(fixtureId) }),
      queryClient.invalidateQueries({ queryKey: getGetAdminDashboardQueryKey() }),
    ])
}
