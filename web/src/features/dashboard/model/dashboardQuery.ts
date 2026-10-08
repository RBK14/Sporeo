import { type AdminDashboardResponse, type GetAdminDashboardParams } from '../api/generated/models'
import { getGetAdminDashboardQueryKey, useGetAdminDashboard } from '../api/generated/dashboardApi'

// Number of most recently changed fixtures requested from the API (1–20).
export const RECENT_FIXTURES_LIMIT = 6

// Dashboard aggregates are considered fresh for one minute before React Query refetches them.
export const DASHBOARD_STALE_TIME_MS = 60_000

const dashboardParams: GetAdminDashboardParams = { RecentFixturesLimit: RECENT_FIXTURES_LIMIT }

// Cache key under which the dashboard response is stored – use it for invalidation and prefetching.
export const dashboardQueryKey = getGetAdminDashboardQueryKey(dashboardParams)

export const useDashboardQuery = <TData = AdminDashboardResponse>(select?: (response: AdminDashboardResponse) => TData) =>
  useGetAdminDashboard<TData>(dashboardParams, {
    query: { queryKey: dashboardQueryKey, staleTime: DASHBOARD_STALE_TIME_MS, select },
  })
