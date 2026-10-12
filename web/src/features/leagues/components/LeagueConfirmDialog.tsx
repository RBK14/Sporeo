import { useTranslation } from 'react-i18next'
import { Alert, Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, Typography } from '@mui/material'
import WarningAmberIcon from '@mui/icons-material/WarningAmber'

import { type ProblemKind } from '@/shared/api/problemKind'

import { type LeagueCommand, type LeagueDialogTarget } from '../model/leagues.types'

// Monitoring is turned on without a warning; turning it off, unlocking and deleting are confirmed with one.
const colorByCommand: Record<LeagueCommand, 'primary' | 'warning' | 'error'> = {
  monitor: 'primary',
  unmonitor: 'warning',
  unlock: 'warning',
  delete: 'error',
}

interface LeagueConfirmDialogProps {
  command: LeagueCommand
  league: LeagueDialogTarget
  isPending: boolean
  error?: ProblemKind
  onClose: () => void
  onConfirm: () => void
}

// Confirms a command sent without a body: monitoring on or off, return to synchronization or soft-delete (which
// cascades to the seasons and fixtures of the league).
export const LeagueConfirmDialog = ({ command, league, isPending, error, onClose, onConfirm }: LeagueConfirmDialogProps) => {
  const { t } = useTranslation()
  const color = colorByCommand[command]
  const provider = league.externalProvider?.name ?? ''

  return (
    <Dialog open onClose={onClose} maxWidth="xs" fullWidth>
      <DialogTitle sx={{ fontWeight: 'fontWeightBold', display: 'flex', alignItems: 'center', gap: 1 }}>
        {color !== 'primary' && <WarningAmberIcon sx={{ color: `${color}.main` }} />}
        {t(`leagues.confirm.${command}.title`)}
      </DialogTitle>
      <DialogContent>
        <Typography variant="body2">{t(`leagues.confirm.${command}.message`, { name: league.name, provider })}</Typography>
        {command === 'delete' && (
          <>
            <Box component="ul" sx={{ mt: 1.5, mb: 0, pl: 2.5, typography: 'body2', color: 'text.secondary' }}>
              <li>{t('leagues.confirm.delete.seasons', { count: league.seasonsCount })}</li>
              {league.isMonitored && <li>{t('leagues.confirm.delete.monitoringStops')}</li>}
              {league.externalProvider && <li>{t('leagues.confirm.delete.syncWontRestore')}</li>}
            </Box>
            <Typography variant="caption" component="p" sx={{ mt: 1.5, color: 'text.disabled' }}>
              {t('leagues.confirm.delete.softDelete')}
            </Typography>
          </>
        )}
        {error && (
          <Alert severity="error" sx={{ mt: 2 }}>
            {t(`leagues.problems.${error}`)}
          </Alert>
        )}
      </DialogContent>
      <DialogActions sx={{ px: 3, pb: 2 }}>
        <Button color="inherit" onClick={onClose} disabled={isPending}>
          {t('leagues.confirm.back')}
        </Button>
        <Button variant="contained" color={color} disableElevation onClick={onConfirm} loading={isPending}>
          {t(`leagues.confirm.${command}.confirm`)}
        </Button>
      </DialogActions>
    </Dialog>
  )
}
