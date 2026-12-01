// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Controller } from 'react-hook-form'
import { Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, TextField, Typography } from '@mui/material'

import { FormAlert } from '@/shared/components/FormAlert'
import { getErrorMessage } from '@/shared/i18n/errorMessage'
import { fieldErrorText } from '@/shared/utils/fieldErrorText'

import { SPORT_NAME_MAX_LENGTH } from '../model/sportForm'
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
          {vm.saveError && (
            <FormAlert severity="error" sx={{ mb: 2 }}>
              {getErrorMessage(t, vm.saveError)}
            </FormAlert>
          )}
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
                  fieldErrorText(t, fieldState.error?.message)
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
