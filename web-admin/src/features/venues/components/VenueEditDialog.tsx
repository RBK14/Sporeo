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

import { VENUE_NAME_MAX_LENGTH } from '../model/venueForm'
import { type VenueDialogTarget } from '../model/venues.types'
import { useVenueEditViewModel } from '../model/useVenueEditViewModel'

interface VenueEditDialogProps {
  venue: VenueDialogTarget
  onClose: () => void
  onSaved: () => void
}

// View of useVenueEditViewModel – mounted only while the dialog is open.
export const VenueEditDialog = ({ venue, onClose, onSaved }: VenueEditDialogProps) => {
  const { t } = useTranslation()
  const vm = useVenueEditViewModel(venue, onSaved)

  const close = () => {
    if (!vm.isSaving) {
      onClose()
    }
  }


  return (
    <Dialog open onClose={close} maxWidth="xs" fullWidth>
      <Box component="form" noValidate onSubmit={(event: FormEvent) => void vm.save(event)}>
        <DialogTitle sx={{ fontWeight: 'fontWeightBold' }}>{t('venues.edit.title')}</DialogTitle>
        <DialogContent sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
          {vm.saveError && (
            <FormAlert severity="error">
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
                label={t('venues.form.name')}
                required
                error={!!fieldState.error}
                helperText={fieldErrorText(t, fieldState.error?.message)}
                slotProps={{ htmlInput: { maxLength: VENUE_NAME_MAX_LENGTH } }}
                sx={{ mt: 1 }}
              />
            )}
          />

          <Typography variant="caption" component="p" sx={{ color: 'text.disabled' }}>
            {t('venues.edit.locationHint')}
          </Typography>
          {venue.externalProvider && (
            <Typography variant="caption" component="p" sx={{ color: 'warning.dark' }}>
              {t('venues.form.lockHint', { provider: venue.externalProvider.displayName })}
            </Typography>
          )}
        </DialogContent>
        <DialogActions sx={{ px: 3, pb: 2 }}>
          <Button color="inherit" onClick={close} disabled={vm.isSaving}>
            {t('venues.form.close')}
          </Button>
          <Button type="submit" variant="contained" disableElevation loading={vm.isSaving}>
            {t('venues.edit.save')}
          </Button>
        </DialogActions>
      </Box>
    </Dialog>
  )
}
