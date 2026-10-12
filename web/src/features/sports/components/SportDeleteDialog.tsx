import { useTranslation } from 'react-i18next'
import { Alert, Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, Typography } from '@mui/material'
import WarningAmberIcon from '@mui/icons-material/WarningAmber'

import { type ProblemKind } from '@/shared/api/problemKind'

import { type Sport } from '../model/sports.types'

interface SportDeleteDialogProps {
  sport: Sport
  isPending: boolean
  error?: ProblemKind
  onClose: () => void
  onConfirm: () => void
}

// Confirms the soft-delete of a sport, which cascades to its leagues, seasons and fixtures.
export const SportDeleteDialog = ({ sport, isPending, error, onClose, onConfirm }: SportDeleteDialogProps) => {
  const { t } = useTranslation()

  return (
    <Dialog open onClose={onClose} maxWidth="xs" fullWidth>
      <DialogTitle sx={{ fontWeight: 'fontWeightBold', display: 'flex', alignItems: 'center', gap: 1 }}>
        <WarningAmberIcon sx={{ color: 'error.main' }} />
        {t('sports.confirm.delete.title')}
      </DialogTitle>
      <DialogContent>
        <Typography variant="body2">{t('sports.confirm.delete.message', { name: sport.name })}</Typography>
        <Box component="ul" sx={{ mt: 1.5, mb: 0, pl: 2.5, typography: 'body2', color: 'text.secondary' }}>
          <li>{t('sports.confirm.delete.leagues', { count: sport.leaguesCount })}</li>
          <li>{t('sports.confirm.delete.seasonsAndFixtures')}</li>
          {sport.externalProvider && <li>{t('sports.confirm.delete.syncWontRestore')}</li>}
        </Box>
        <Typography variant="caption" component="p" sx={{ mt: 1.5, color: 'text.disabled' }}>
          {t('sports.confirm.delete.softDelete')}
        </Typography>
        {error && (
          <Alert severity="error" sx={{ mt: 2 }}>
            {t(`sports.problems.${error}`)}
          </Alert>
        )}
      </DialogContent>
      <DialogActions sx={{ px: 3, pb: 2 }}>
        <Button color="inherit" onClick={onClose} disabled={isPending}>
          {t('sports.confirm.back')}
        </Button>
        <Button variant="contained" color="error" disableElevation onClick={onConfirm} loading={isPending}>
          {t('sports.confirm.delete.confirm')}
        </Button>
      </DialogActions>
    </Dialog>
  )
}
