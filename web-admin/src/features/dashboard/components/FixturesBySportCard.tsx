// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'

import { EmptyState } from '@/shared/components/EmptyState'
import { HorizontalBarChart } from '@/shared/components/HorizontalBarChart'
import { SectionCard } from '@/shared/components/SectionCard'
import { formatNumber } from '@/shared/utils/formatters'

import { type DashboardSportFixtures } from '../model/dashboard.types'

interface FixturesBySportCardProps {
  sports: DashboardSportFixtures[]
}

export const FixturesBySportCard = ({ sports }: FixturesBySportCardProps) => {
  const { t } = useTranslation()

  return (
    <SectionCard title={t('dashboard.fixturesBySport.title')}>
      {sports.length === 0 ? (
        <EmptyState message={t('dashboard.fixturesBySport.empty')} />
      ) : (
        <HorizontalBarChart
          items={sports.map((sport) => ({
            key: sport.sportId,
            label: sport.sportName,
            valueLabel: formatNumber(sport.fixtures),
            ratio: sport.fixturesRatio,
            tooltip: t('dashboard.fixturesBySport.tooltip', { fixtures: formatNumber(sport.fixtures) }),
          }))}
        />
      )}
    </SectionCard>
  )
}
