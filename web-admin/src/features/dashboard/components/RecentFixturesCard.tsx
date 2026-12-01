// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { createLink } from '@tanstack/react-router'
import { Box, Button, Link, Typography } from '@mui/material'

import { EmptyState } from '@/shared/components/EmptyState'
import { FixtureStatusChip } from '@/shared/components/FixtureStatusChip'
import { SectionCard } from '@/shared/components/SectionCard'
import { SyncStateChip } from '@/shared/components/SyncStateChip'
import { formatDateTime } from '@/shared/utils/formatters'

import { type DashboardRecentFixture } from '../model/dashboard.types'

const ButtonLink = createLink(Button)
const RouterLink = createLink(Link)

interface RecentFixturesCardProps {
  fixtures: DashboardRecentFixture[]
}

export const RecentFixturesCard = ({ fixtures }: RecentFixturesCardProps) => {
  const { t } = useTranslation()

  return (
    <SectionCard
      title={t('dashboard.recentFixtures.title')}
      action={
        <ButtonLink to="/fixtures" size="small" sx={{ flexShrink: 0 }}>
          {t('dashboard.recentFixtures.viewAll')}
        </ButtonLink>
      }
    >
      {fixtures.length === 0 ? (
        <EmptyState message={t('dashboard.recentFixtures.empty')} />
      ) : (
        <Box component="ul" sx={{ listStyle: 'none', m: 0, p: 0 }}>
          {fixtures.map((fixture) => (
            <Box
              component="li"
              key={fixture.id}
              sx={{
                display: 'flex',
                justifyContent: 'space-between',
                alignItems: 'center',
                gap: 2,
                py: 1.25,
                px: 1,
                borderBottom: 1,
                borderColor: 'divider',
                '&:last-of-type': { borderBottom: 0 },
              }}
            >
              <Box sx={{ minWidth: 0 }}>
                <RouterLink
                  to="/fixtures/$fixtureId"
                  params={{ fixtureId: fixture.id }}
                  variant="subtitle2"
                  color="textPrimary"
                  underline="hover"
                  noWrap
                  sx={{ display: 'block' }}
                >
                  {fixture.name}
                </RouterLink>
                <Typography variant="caption" component="p" noWrap sx={{ color: 'text.secondary' }}>
                  {[fixture.sportName, fixture.leagueName, formatDateTime(fixture.startDate)]
                    .filter(Boolean)
                    .join(' · ')}
                </Typography>
                <Typography variant="caption" component="p" sx={{ color: 'text.disabled' }}>
                  {t('dashboard.recentFixtures.lastChanged', { date: formatDateTime(fixture.lastChangedOn) })}
                </Typography>
              </Box>
              <Box sx={{ display: 'flex', gap: 0.5, flexWrap: 'wrap', justifyContent: 'flex-end', flexShrink: 0 }}>
                <FixtureStatusChip status={fixture.status} />
                <SyncStateChip syncState={fixture.syncState} />
              </Box>
            </Box>
          ))}
        </Box>
      )}
    </SectionCard>
  )
}
