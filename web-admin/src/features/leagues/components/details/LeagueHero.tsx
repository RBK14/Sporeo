// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ReactElement, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Box, Button, Paper, Typography } from '@mui/material'
import CloudSyncOutlinedIcon from '@mui/icons-material/CloudSyncOutlined'
import DateRangeOutlinedIcon from '@mui/icons-material/DateRangeOutlined'
import EmojiEventsOutlinedIcon from '@mui/icons-material/EmojiEventsOutlined'
import PublicOutlinedIcon from '@mui/icons-material/PublicOutlined'
import SportsSoccerOutlinedIcon from '@mui/icons-material/SportsSoccerOutlined'

import { DeletedChip } from '@/shared/components/DeletedChip'
import { DetailsCover } from '@/shared/components/details/DetailsCover'
import { StatusChip } from '@/shared/components/StatusChip'
import { SyncStateChip } from '@/shared/components/SyncStateChip'

import { canRunLeagueAction } from '../../model/leagueActions'
import { type LeagueDetails, type LeagueDialogKind, type LeagueDialogTarget } from '../../model/leagues.types'
import { leagueActionAppearance } from '../leagueActionIcons'

const actionKinds: readonly LeagueDialogKind[] = ['edit', 'monitor', 'unmonitor', 'unlock', 'delete']

const MetaItem = ({ icon, children }: { icon: ReactElement; children: ReactNode }) => (
  <Box
    component="li"
    sx={{ display: 'flex', alignItems: 'center', gap: 0.75, minWidth: 0, '& svg': { fontSize: 18, color: 'text.disabled' } }}
  >
    {icon}
    <Typography variant="body2" noWrap sx={{ color: 'text.secondary' }}>
      {children}
    </Typography>
  </Box>
)

interface LeagueHeroProps {
  league: LeagueDetails
  // The league as the action rules see it.
  target: LeagueDialogTarget
  onAction: (kind: LeagueDialogKind) => void
}

// Top of the details page: cover photo (placeholder until the API stores photos), states, key facts and the actions
// available for the league. The league name is not repeated here – it is the page title in the TopBar.
export const LeagueHero = ({ league, target, onAction }: LeagueHeroProps) => {
  const { t } = useTranslation()
  const availableActions = actionKinds.filter((kind) => canRunLeagueAction(kind, target))

  return (
    <Paper variant="outlined" component="section" sx={{ borderRadius: 2, overflow: 'hidden' }}>
      <DetailsCover icon={<EmojiEventsOutlinedIcon aria-hidden />} isMuted={league.audit.isDeleted} />

      <Box
        sx={{
          p: 2.5,
          display: 'flex',
          flexDirection: { xs: 'column', md: 'row' },
          alignItems: { md: 'flex-end' },
          justifyContent: 'space-between',
          gap: 2,
        }}
      >
        <Box sx={{ minWidth: 0, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
          <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 0.75 }}>
            <StatusChip
              label={league.isMonitored ? t('leagues.details.monitored') : t('leagues.details.notMonitored')}
              color={league.isMonitored ? 'success' : 'neutral'}
            />
            <SyncStateChip syncState={league.syncState} />
            {league.audit.isDeleted && <DeletedChip label={t('leagues.deleted')} deletedOn={league.audit.deletedOn} />}
          </Box>
          <Box
            component="ul"
            sx={{ listStyle: 'none', m: 0, p: 0, display: 'flex', flexWrap: 'wrap', columnGap: 3, rowGap: 1 }}
          >
            <MetaItem icon={<SportsSoccerOutlinedIcon />}>{league.sport.name}</MetaItem>
            <MetaItem icon={<PublicOutlinedIcon />}>{league.country ?? t('leagues.details.noCountry')}</MetaItem>
            <MetaItem icon={<DateRangeOutlinedIcon />}>
              {t('leagues.details.seasonsSummary', { count: league.seasonsCount })}
            </MetaItem>
            <MetaItem icon={<CloudSyncOutlinedIcon />}>
              {league.externalProvider?.displayName ?? t('common.provider.none')}
            </MetaItem>
          </Box>
        </Box>

        {availableActions.length > 0 && (
          <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, flexShrink: 0 }}>
            {availableActions.map((kind) => {
              const { icon, color } = leagueActionAppearance[kind]

              return (
                <Button
                  key={kind}
                  variant="outlined"
                  size="small"
                  color={color ?? 'inherit'}
                  startIcon={icon}
                  onClick={() => onAction(kind)}
                >
                  {t(`leagues.actions.${kind}Hint`)}
                </Button>
              )
            })}
          </Box>
        )}
      </Box>
    </Paper>
  )
}
