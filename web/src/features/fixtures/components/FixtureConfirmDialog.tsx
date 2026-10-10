import { useTranslation } from 'react-i18next'
import {
  Alert,
  Box,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Typography,
} from '@mui/material'
import WarningAmberIcon from '@mui/icons-material/WarningAmber'

import { type ProblemKind } from '@/shared/api/problemKind'

import { type FixtureCommand, type FixtureDialogTarget } from '../model/fixtures.types'

interface FixtureConfirmDialogProps {
  command: FixtureCommand
  fixture: FixtureDialogTarget
  isPending: boolean
  error?: ProblemKind
  onClose: () => void
  onConfirm: () => void
}

// Confirms a command sent without a body: cancel, return to synchronization or soft-delete.
export const FixtureConfirmDialog = ({ command, fixture, isPending, error, onClose, onConfirm }: FixtureConfirmDialogProps) => {
  const { t } = useTranslation()
  const color = command === 'unlock' ? 'warning' : 'error'
  const provider = fixture.externalProvider?.name ?? ''

  return (
    <Dialog open onClose={onClose} maxWidth="xs" fullWidth>
      <DialogTitle sx={{ fontWeight: 'fontWeightBold', display: 'flex', alignItems: 'center', gap: 1 }}>
        <WarningAmberIcon sx={{ color: `${color}.main` }} />
        {t(`fixtures.confirm.${command}.title`)}
      </DialogTitle>
      <DialogContent>
        <Typography variant="body2">{t(`fixtures.confirm.${command}.message`, { name: fixture.name, provider })}</Typography>
        {command === 'delete' && (
          <>
            {fixture.externalProvider && (
              <Box component="ul" sx={{ mt: 1.5, mb: 0, pl: 2.5, typography: 'body2', color: 'text.secondary' }}>
                <li>{t('fixtures.confirm.delete.syncWontRestore')}</li>
              </Box>
            )}
            <Typography variant="caption" component="p" sx={{ mt: 1.5, color: 'text.disabled' }}>
              {t('fixtures.confirm.delete.softDelete')}
            </Typography>
          </>
        )}
        {error && (
          <Alert severity="error" sx={{ mt: 2 }}>
            {t(`fixtures.problems.${error}`)}
          </Alert>
        )}
      </DialogContent>
      <DialogActions sx={{ px: 3, pb: 2 }}>
        <Button color="inherit" onClick={onClose} disabled={isPending}>
          {t('fixtures.confirm.back')}
        </Button>
        <Button variant="contained" color={color} disableElevation onClick={onConfirm} loading={isPending}>
          {t(`fixtures.confirm.${command}.confirm`)}
        </Button>
      </DialogActions>
    </Dialog>
  )
}
