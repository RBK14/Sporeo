import { type ReactElement, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Box, Button, Paper, Tooltip, Typography } from '@mui/material'
import AddPhotoAlternateOutlinedIcon from '@mui/icons-material/AddPhotoAlternateOutlined'
import DeleteOutlinedIcon from '@mui/icons-material/DeleteOutlined'
import EditIcon from '@mui/icons-material/Edit'
import EmojiEventsOutlinedIcon from '@mui/icons-material/EmojiEventsOutlined'
import EventOutlinedIcon from '@mui/icons-material/EventOutlined'
import LockOpenIcon from '@mui/icons-material/LockOpen'
import PlaceOutlinedIcon from '@mui/icons-material/PlaceOutlined'
import StadiumOutlinedIcon from '@mui/icons-material/StadiumOutlined'
import SwapHorizIcon from '@mui/icons-material/SwapHoriz'

import { FixtureStatusChip } from '@/shared/components/FixtureStatusChip'
import { StatusChip } from '@/shared/components/StatusChip'
import { SyncStateChip } from '@/shared/components/SyncStateChip'
import { formatDateTime } from '@/shared/utils/formatters'

import { canRunFixtureAction } from '../../model/fixtureActions'
import { type FixtureDialogKind } from '../../model/fixtures.types'
import { type FixtureDetails } from '../../model/mapFixtureDetails'

const actions: readonly { kind: FixtureDialogKind; icon: ReactElement; color: 'inherit' | 'warning' | 'error' }[] = [
  { kind: 'edit', icon: <EditIcon />, color: 'inherit' },
  { kind: 'status', icon: <SwapHorizIcon />, color: 'inherit' },
  { kind: 'unlock', icon: <LockOpenIcon />, color: 'warning' },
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

interface FixtureHeroProps {
  fixture: FixtureDetails
  onAction: (kind: FixtureDialogKind) => void
}

// Top of the details page: cover photo (placeholder until the API stores photos), states, key facts and actions.
// The fixture name is not repeated here – it is the page title in the TopBar.
export const FixtureHero = ({ fixture, onAction }: FixtureHeroProps) => {
  const { t } = useTranslation()
  const competition = [fixture.sport.name, fixture.league?.name, fixture.season?.name].filter(Boolean).join(' · ')
  const availableActions = actions.filter(({ kind }) => canRunFixtureAction(kind, fixture.actionState))

  return (
    <Paper variant="outlined" component="section" sx={{ borderRadius: 2, overflow: 'hidden' }}>
      <Box
        sx={{
          position: 'relative',
          height: { xs: 120, md: 168 },
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'center',
          background: (theme) => theme.palette.brand.gradient,
          opacity: fixture.audit.isDeleted ? 0.5 : 1,
        }}
      >
        <StadiumOutlinedIcon aria-hidden sx={{ fontSize: 72, color: 'common.white', opacity: 0.35 }} />
        <Tooltip title={t('fixtures.details.comingSoonHint')}>
          <Box component="span" sx={{ position: 'absolute', right: 12, bottom: 12 }}>
            <Button
              size="small"
              variant="contained"
              color="inherit"
              disableElevation
              disabled
              startIcon={<AddPhotoAlternateOutlinedIcon />}
              sx={{ bgcolor: 'background.paper', '&.Mui-disabled': { bgcolor: 'background.paper', opacity: 0.85 } }}
            >
              {t('fixtures.details.cover.add')}
            </Button>
          </Box>
        </Tooltip>
      </Box>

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
            <FixtureStatusChip status={fixture.status} />
            <SyncStateChip syncState={fixture.sync.state} />
            {fixture.audit.isDeleted && <StatusChip label={t('fixtures.deleted')} color="error" />}
          </Box>
          <Box
            component="ul"
            sx={{ listStyle: 'none', m: 0, p: 0, display: 'flex', flexWrap: 'wrap', columnGap: 3, rowGap: 1 }}
          >
            <MetaItem icon={<EventOutlinedIcon />}>{formatDateTime(fixture.startDate)}</MetaItem>
            <MetaItem icon={<PlaceOutlinedIcon />}>{fixture.venue?.name ?? t('fixtures.noVenue')}</MetaItem>
            <MetaItem icon={<EmojiEventsOutlinedIcon />}>{competition}</MetaItem>
          </Box>
        </Box>

        {availableActions.length > 0 && (
          <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, flexShrink: 0 }}>
            {availableActions.map(({ kind, icon, color }) => (
              <Button key={kind} variant="outlined" size="small" color={color} startIcon={icon} onClick={() => onAction(kind)}>
                {t(`fixtures.actions.${kind}Hint`)}
              </Button>
            ))}
          </Box>
        )}
      </Box>
    </Paper>
  )
}
