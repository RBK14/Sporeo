// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { Box } from '@mui/material'

import { ErrorState } from '@/shared/components/ErrorState'
import { LoadingState } from '@/shared/components/LoadingState'
import { usePageSubtitle } from '@/shared/layout/usePageSubtitle'
import { formatDateTime } from '@/shared/utils/formatters'

import { DashboardCountersGrid } from '../components/DashboardCountersGrid'
import { FixturesBySportCard } from '../components/FixturesBySportCard'
import { RecentFixturesCard } from '../components/RecentFixturesCard'

import { useGetAdminDashboard } from '../api/generated/dashboardApi'
import { mapDashboard } from '../model/mapDashboard'

// Number of most recently changed fixtures requested from the API (1–20).
const RECENT_FIXTURES_LIMIT = 6

// Dashboard aggregates are considered fresh for one minute before React Query refetches them.
const DASHBOARD_STALE_TIME_MS = 60_000

export const DashboardPage = () => {
  const { t } = useTranslation()

  // TODO: Move this query to a dedicated model/dashboardQuery.ts once any of these applies:
  //  - a second consumer needs a different slice of the same data (e.g. a sidebar badge) → hook with a generic `select`,
  //  - the dashboard is prefetched (router loader, link hover) or updated via setQueryData → shared query options,
  //  - the params or staleTime have to be repeated in more than one place → a single definition.
  // Invalidation after mutations does not need it: invalidateQueries({ queryKey: getGetAdminDashboardQueryKey() }).
  const { data, error, isLoading, isError } = useGetAdminDashboard(
    { RecentFixturesLimit: RECENT_FIXTURES_LIMIT },
    { query: { staleTime: DASHBOARD_STALE_TIME_MS, select: mapDashboard } },
  )

  const subtitle = data
    ? `${t('dashboard.subtitle')} · ${t('dashboard.generatedOn', { date: formatDateTime(data.generatedOn) })}`
    : t('dashboard.subtitle')
  usePageSubtitle(subtitle)

  return (
    <Box>
      {isLoading && <LoadingState label={t('common.states.loading')} />}

      {/* A failed background refetch keeps the cached data, so the error replaces content only without data. */}
      {isError && !data && (
        <ErrorState title={t('common.states.errorTitle')} error={error ?? undefined} />
      )}

      {data && (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 3 }}>
          <DashboardCountersGrid counters={data.counters} />
          <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', lg: '3fr 2fr' }, gap: 2 }}>
            <RecentFixturesCard fixtures={data.recentFixtures} />
            <FixturesBySportCard sports={data.fixturesBySport} />
          </Box>
        </Box>
      )}
    </Box>
  )
}
