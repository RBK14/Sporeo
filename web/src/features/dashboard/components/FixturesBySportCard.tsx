import { useTranslation } from 'react-i18next'

import { EmptyState } from '@/shared/components/EmptyState'
import { SectionCard } from '@/shared/components/SectionCard'
import { StackedBarChart } from '@/shared/components/StackedBarChart'
import { chartColorCycle } from '@/shared/themes'
import { formatNumber } from '@/shared/utils/formatters'

import { type DashboardSportFixtures } from '../model/dashboard.types'

interface FixturesBySportCardProps {
  sports: DashboardSportFixtures[]
}

export const FixturesBySportCard = ({ sports }: FixturesBySportCardProps) => {
  const { t } = useTranslation()

  return (
    <SectionCard title={t('dashboard.fixturesBySport.title')} subtitle={t('dashboard.fixturesBySport.legend')}>
      {sports.length === 0 ? (
        <EmptyState message={t('dashboard.fixturesBySport.empty')} />
      ) : (
        <StackedBarChart
          items={sports.map((sport, index) => ({
            key: sport.sportId,
            label: sport.sportName,
            valueLabel: formatNumber(sport.fixtures),
            totalRatio: sport.fixturesRatio,
            highlightRatio: sport.upcomingRatio,
            color: chartColorCycle[index % chartColorCycle.length],
            tooltip: t('dashboard.fixturesBySport.tooltip', {
              fixtures: formatNumber(sport.fixtures),
              upcoming: formatNumber(sport.upcomingFixtures),
            }),
          }))}
        />
      )}
    </SectionCard>
  )
}
