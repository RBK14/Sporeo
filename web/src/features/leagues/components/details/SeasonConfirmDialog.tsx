import { useTranslation } from 'react-i18next'
import { Alert, Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, Typography } from '@mui/material'
import WarningAmberIcon from '@mui/icons-material/WarningAmber'

import { type ProblemKind } from '@/shared/api/problemKind'

import { type LeagueDetails, type SeasonCommand, type LeagueSeason } from '../../model/leagues.types'

interface SeasonConfirmDialogProps {
  command: SeasonCommand
  season: LeagueSeason
  league: LeagueDetails
  isPending: boolean
  error?: ProblemKind
  onClose: () => void
  onConfirm: () => void
}

// Confirms a season command: making it the current season of the league, or its soft-delete (which cascades to its
// fixtures).
export const SeasonConfirmDialog = ({
  command,
  season,
  league,
  isPending,
  error,
  onClose,
  onConfirm,
}: SeasonConfirmDialogProps) => {
  const { t } = useTranslation()
  const isDelete = command === 'delete'
  const currentSeason = league.seasons.find((other) => other.isCurrent && other.id !== season.id)
  const provider = league.externalProvider?.name

  // Only the consequences that apply are listed.
  const consequences = (
    (isDelete
      ? [
          t('leagues.seasons.confirm.delete.fixtures', { count: season.fixturesCount }),
          season.isCurrent && t('leagues.seasons.confirm.delete.wasCurrent'),
          season.externalProvider && t('leagues.seasons.confirm.delete.syncWontRestore'),
        ]
      : [
          currentSeason && t('leagues.seasons.confirm.setCurrent.replaces', { name: currentSeason.name }),
          provider && t('leagues.seasons.confirm.setCurrent.syncMayOverride', { provider }),
        ]) as (string | false | undefined)[]
  ).filter((consequence): consequence is string => !!consequence)

  return (
    <Dialog open onClose={onClose} maxWidth="xs" fullWidth>
      <DialogTitle sx={{ fontWeight: 'fontWeightBold', display: 'flex', alignItems: 'center', gap: 1 }}>
        {isDelete && <WarningAmberIcon sx={{ color: 'error.main' }} />}
        {t(`leagues.seasons.confirm.${command}.title`)}
      </DialogTitle>
      <DialogContent>
        <Typography variant="body2">{t(`leagues.seasons.confirm.${command}.message`, { name: season.name })}</Typography>
        {consequences.length > 0 && (
          <Box component="ul" sx={{ mt: 1.5, mb: 0, pl: 2.5, typography: 'body2', color: 'text.secondary' }}>
            {consequences.map((consequence) => (
              <li key={consequence}>{consequence}</li>
            ))}
          </Box>
        )}
        {isDelete && (
          <Typography variant="caption" component="p" sx={{ mt: 1.5, color: 'text.disabled' }}>
            {t('leagues.seasons.confirm.delete.softDelete')}
          </Typography>
        )}
        {error && (
          <Alert severity="error" sx={{ mt: 2 }}>
            {t(`leagues.seasons.problems.${error}`)}
          </Alert>
        )}
      </DialogContent>
      <DialogActions sx={{ px: 3, pb: 2 }}>
        <Button color="inherit" onClick={onClose} disabled={isPending}>
          {t('leagues.seasons.confirm.back')}
        </Button>
        <Button
          variant="contained"
          color={isDelete ? 'error' : 'primary'}
          disableElevation
          onClick={onConfirm}
          loading={isPending}
        >
          {t(`leagues.seasons.confirm.${command}.confirm`)}
        </Button>
      </DialogActions>
    </Dialog>
  )
}
