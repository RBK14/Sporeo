// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ReactElement, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Box, Button, Paper, Tooltip, Typography } from '@mui/material'
import CloudSyncOutlinedIcon from '@mui/icons-material/CloudSyncOutlined'
import DeleteOutlinedIcon from '@mui/icons-material/DeleteOutlined'
import EditIcon from '@mui/icons-material/Edit'
import EmojiEventsOutlinedIcon from '@mui/icons-material/EmojiEventsOutlined'
import SportsSoccerOutlinedIcon from '@mui/icons-material/SportsSoccerOutlined'
import VisibilityOutlinedIcon from '@mui/icons-material/VisibilityOutlined'

import { DeletedChip } from '@/shared/components/DeletedChip'
import { DetailsCover } from '@/shared/components/details/DetailsCover'
import { StatusChip } from '@/shared/components/StatusChip'

import { type Sport, type SportDialogKind } from '../../model/sports.types'

const actions: readonly { kind: SportDialogKind; icon: ReactElement; color: 'inherit' | 'error' }[] = [
  { kind: 'edit', icon: <EditIcon />, color: 'inherit' },
  { kind: 'delete', icon: <DeleteOutlinedIcon />, color: 'error' },
]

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

interface SportHeroProps {
  sport: Sport
  onAction: (kind: SportDialogKind) => void
}

// Top of the details page: cover photo (placeholder until the API stores photos), states, key facts and actions.
// The sport name is not repeated here – it is the page title in the TopBar.
export const SportHero = ({ sport, onAction }: SportHeroProps) => {
  const { t } = useTranslation()
  const isActive = sport.monitoredLeaguesCount > 0

  return (
    <Paper variant="outlined" component="section" sx={{ borderRadius: 2, overflow: 'hidden' }}>
      <DetailsCover icon={<SportsSoccerOutlinedIcon aria-hidden />} isMuted={sport.audit.isDeleted} />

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
            <Tooltip title={t('sports.activeHint')}>
              <span>
                <StatusChip
                  label={isActive ? t('sports.details.active') : t('sports.details.inactive')}
                  color={isActive ? 'success' : 'neutral'}
                />
              </span>
            </Tooltip>
            {sport.audit.isDeleted && <DeletedChip label={t('sports.deleted')} deletedOn={sport.audit.deletedOn} />}
          </Box>
          <Box
            component="ul"
            sx={{ listStyle: 'none', m: 0, p: 0, display: 'flex', flexWrap: 'wrap', columnGap: 3, rowGap: 1 }}
          >
            <MetaItem icon={<EmojiEventsOutlinedIcon />}>
              {t('sports.details.leaguesSummary', { count: sport.leaguesCount })}
            </MetaItem>
            <MetaItem icon={<VisibilityOutlinedIcon />}>
              {t('sports.details.monitoredSummary', { count: sport.monitoredLeaguesCount })}
            </MetaItem>
            <MetaItem icon={<CloudSyncOutlinedIcon />}>
              {sport.externalProvider?.displayName ?? t('common.provider.none')}
            </MetaItem>
          </Box>
        </Box>

        {/* Deleted sports cannot be changed. */}
        {!sport.audit.isDeleted && (
          <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, flexShrink: 0 }}>
            {actions.map(({ kind, icon, color }) => (
              <Button key={kind} variant="outlined" size="small" color={color} startIcon={icon} onClick={() => onAction(kind)}>
                {t(`sports.actions.${kind}Hint`)}
              </Button>
            ))}
          </Box>
        )}
      </Box>
    </Paper>
  )
}
