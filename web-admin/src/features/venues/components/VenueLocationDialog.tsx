// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Alert, Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, Typography } from '@mui/material'

import { FormAlert } from '@/shared/components/FormAlert'
import { LoadingState } from '@/shared/components/LoadingState'
import { getErrorMessage } from '@/shared/i18n/errorMessage'

import { type VenueDialogTarget } from '../model/venues.types'
import { useVenueLocationViewModel } from '../model/useVenueLocationViewModel'
import { VenueLocationFields } from './VenueLocationFields'

interface VenueLocationDialogProps {
  venue: VenueDialogTarget
  onClose: () => void
  onSaved: () => void
}

// View of useVenueLocationViewModel – mounted only while the dialog is open.
export const VenueLocationDialog = ({ venue, onClose, onSaved }: VenueLocationDialogProps) => {
  const { t } = useTranslation()
  const vm = useVenueLocationViewModel(venue.id, onSaved)

  const close = () => {
    if (!vm.isSaving) {
      onClose()
    }
  }

  return (
    <Dialog open onClose={close} maxWidth="sm" fullWidth>
      <Box component="form" noValidate onSubmit={(event: FormEvent) => void vm.save(event)}>
        <DialogTitle sx={{ fontWeight: 'fontWeightBold' }}>
          {t('venues.location.title')}
          <Typography variant="body2" component="span" sx={{ display: 'block', color: 'text.secondary' }}>
            {venue.name}
          </Typography>
        </DialogTitle>
        <DialogContent sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
          {vm.isLoading && <LoadingState label={t('common.states.loading')} />}
          {vm.isLoadError && <Alert severity="error">{t('venues.location.loadError')}</Alert>}
          {vm.saveError && (
            <FormAlert severity="error">
              {getErrorMessage(t, vm.saveError)}
            </FormAlert>
          )}

          {!vm.isLoading && !vm.isLoadError && (
            <>
              <Box sx={{ pt: 1 }}>
                <VenueLocationFields control={vm.form.control} requireCoordinates />
              </Box>
              <Typography variant="caption" component="p" sx={{ color: 'text.disabled' }}>
                {t('venues.location.addressHint')}
              </Typography>
              {venue.externalProvider && (
                <Typography variant="caption" component="p" sx={{ color: 'warning.dark' }}>
                  {t('venues.form.lockHint', { provider: venue.externalProvider.displayName })}
                </Typography>
              )}
            </>
          )}
        </DialogContent>
        <DialogActions sx={{ px: 3, pb: 2 }}>
          <Button color="inherit" onClick={close} disabled={vm.isSaving}>
            {t('venues.form.close')}
          </Button>
          <Button
            type="submit"
            variant="contained"
            disableElevation
            loading={vm.isSaving}
            disabled={vm.isLoading || vm.isLoadError}
          >
            {t('venues.location.save')}
          </Button>
        </DialogActions>
      </Box>
    </Dialog>
  )
}
