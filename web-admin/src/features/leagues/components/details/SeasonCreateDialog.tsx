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

import { SEASON_NAME_MAX_LENGTH } from '../../model/seasonForm'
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
                label={t('leagues.seasons.form.name')}
                required
                error={!!fieldState.error}
                helperText={
                  fieldErrorText(t, fieldState.error?.message)
                }
                slotProps={{ htmlInput: { maxLength: SEASON_NAME_MAX_LENGTH } }}
                sx={{ mt: 1 }}
              />
            )}
          />
          <Typography variant="caption" component="p" sx={{ mt: 1, color: 'text.disabled' }}>
            {t('leagues.seasons.form.hint')}
          </Typography>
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
