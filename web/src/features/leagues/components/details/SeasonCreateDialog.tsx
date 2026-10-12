import { type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Controller } from 'react-hook-form'
import { Alert, Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, TextField, Typography } from '@mui/material'

import { SEASON_NAME_MAX_LENGTH, type SeasonFormErrorKey } from '../../model/seasonForm'
import { useSeasonCreateViewModel } from '../../model/useSeasonCreateViewModel'

interface SeasonCreateDialogProps {
  leagueId: string
  onClose: () => void
  onCreated: () => void
}

// View of useSeasonCreateViewModel – mounted only while the dialog is open.
export const SeasonCreateDialog = ({ leagueId, onClose, onCreated }: SeasonCreateDialogProps) => {
  const { t } = useTranslation()
  const vm = useSeasonCreateViewModel(leagueId, onCreated)

  const close = () => {
    if (!vm.isSaving) {
      onClose()
    }
  }

  return (
    <Dialog open onClose={close} maxWidth="xs" fullWidth>
      <Box component="form" noValidate onSubmit={(event: FormEvent) => void vm.save(event)}>
        <DialogTitle sx={{ fontWeight: 'fontWeightBold' }}>{t('leagues.seasons.form.title')}</DialogTitle>
        <DialogContent>
          <Controller
            name="name"
            control={vm.form.control}
            render={({ field, fieldState }) => (
              <TextField
                {...field}
                autoFocus
                fullWidth
                size="small"
                label={t('leagues.seasons.form.name')}
                required
                error={!!fieldState.error}
                helperText={
                  fieldState.error?.message &&
                  t(`leagues.seasons.form.errors.${fieldState.error.message as SeasonFormErrorKey}`)
                }
                slotProps={{ htmlInput: { maxLength: SEASON_NAME_MAX_LENGTH } }}
                sx={{ mt: 1 }}
              />
            )}
          />
          <Typography variant="caption" component="p" sx={{ mt: 1, color: 'text.disabled' }}>
            {t('leagues.seasons.form.hint')}
          </Typography>

          {vm.saveError && (
            <Alert severity="error" sx={{ mt: 2 }}>
              {t(`leagues.seasons.problems.${vm.saveError}`)}
            </Alert>
          )}
        </DialogContent>
        <DialogActions sx={{ px: 3, pb: 2 }}>
          <Button color="inherit" onClick={close} disabled={vm.isSaving}>
            {t('leagues.seasons.form.close')}
          </Button>
          <Button type="submit" variant="contained" disableElevation loading={vm.isSaving}>
            {t('leagues.seasons.form.save')}
          </Button>
        </DialogActions>
      </Box>
    </Dialog>
  )
}
