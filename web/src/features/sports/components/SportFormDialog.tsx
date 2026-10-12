import { type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Controller } from 'react-hook-form'
import { Alert, Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, TextField, Typography } from '@mui/material'

import { SPORT_NAME_MAX_LENGTH, type SportFormErrorKey } from '../model/sportForm'
import { type Sport } from '../model/sports.types'
import { useSportFormViewModel } from '../model/useSportFormViewModel'

interface SportFormDialogProps {
  // Renamed when given, created otherwise.
  sport?: Sport
  onClose: () => void
  onSaved: () => void
}

// View of useSportFormViewModel – mounted only while the dialog is open.
export const SportFormDialog = ({ sport, onClose, onSaved }: SportFormDialogProps) => {
  const { t } = useTranslation()
  const vm = useSportFormViewModel(sport, onSaved)

  const close = () => {
    if (!vm.isSaving) {
      onClose()
    }
  }

  return (
    <Dialog open onClose={close} maxWidth="xs" fullWidth>
      <Box component="form" noValidate onSubmit={(event: FormEvent) => void vm.save(event)}>
        <DialogTitle sx={{ fontWeight: 'fontWeightBold' }}>
          {vm.isEdit ? t('sports.edit.title') : t('sports.create.title')}
        </DialogTitle>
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
                label={t('sports.form.name')}
                required
                error={!!fieldState.error}
                helperText={
                  fieldState.error?.message &&
                  t(`sports.form.errors.${fieldState.error.message as SportFormErrorKey}`)
                }
                slotProps={{ htmlInput: { maxLength: SPORT_NAME_MAX_LENGTH } }}
                sx={{ mt: 1 }}
              />
            )}
          />
          {!vm.isEdit && (
            <Typography variant="caption" component="p" sx={{ mt: 1, color: 'text.disabled' }}>
              {t('sports.form.importHint')}
            </Typography>
          )}

          {vm.saveError && (
            <Alert severity="error" sx={{ mt: 2 }}>
              {t(`sports.problems.${vm.saveError}`)}
            </Alert>
          )}
        </DialogContent>
        <DialogActions sx={{ px: 3, pb: 2 }}>
          <Button color="inherit" onClick={close} disabled={vm.isSaving}>
            {t('sports.form.close')}
          </Button>
          <Button type="submit" variant="contained" disableElevation loading={vm.isSaving}>
            {vm.isEdit ? t('sports.edit.save') : t('sports.create.save')}
          </Button>
        </DialogActions>
      </Box>
    </Dialog>
  )
}
