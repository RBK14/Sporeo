import { useTranslation } from 'react-i18next'
import { Box } from '@mui/material'

import { ErrorState } from '@/shared/components/ErrorState'
import { LoadingState } from '@/shared/components/LoadingState'
import { PageHeader } from '@/shared/components/PageHeader'
import { formatDateTime } from '@/shared/utils/formatters'

import { DashboardCountersGrid } from '../components/DashboardCountersGrid'
import { FixturesBySportCard } from '../components/FixturesBySportCard'
import { RecentFixturesCard } from '../components/RecentFixturesCard'

import { useDashboardQuery } from '../model/dashboardQuery'
import { mapDashboard } from '../model/mapDashboard'

export const DashboardPage = () => {
  const { t } = useTranslation()
  const { data, isLoading, isError } = useDashboardQuery(mapDashboard)

  const subtitle = data
    ? `${t('dashboard.subtitle')} · ${t('dashboard.generatedOn', { date: formatDateTime(data.generatedOn) })}`
    : t('dashboard.subtitle')

  return (
    <Box>
      <PageHeader title={t('dashboard.greeting')} subtitle={subtitle} />

      {isLoading && <LoadingState label={t('common.states.loading')} />}

      {isError && <ErrorState title={t('common.states.errorTitle')} message={t('common.states.errorMessage')} />}

      {data && !isError && (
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
