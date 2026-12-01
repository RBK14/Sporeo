// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Controller } from 'react-hook-form'
import {
  Alert,
  Box,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  TextField,
} from '@mui/material'

import { FormAlert } from '@/shared/components/FormAlert'
import { LoadingState } from '@/shared/components/LoadingState'
import { getErrorMessage } from '@/shared/i18n/errorMessage'
import { fieldErrorText } from '@/shared/utils/fieldErrorText'

import { FIXTURE_NAME_MAX_LENGTH } from '../model/fixtureEditForm'
import { useFixtureEditViewModel } from '../model/useFixtureEditViewModel'
import { FixtureVenueField } from './FixtureVenueField'

interface FixtureEditDialogProps {
  fixtureId: string
  onClose: () => void
  onSaved: () => void
}

// View of useFixtureEditViewModel – mounted only while the dialog is open.
export const FixtureEditDialog = ({ fixtureId, onClose, onSaved }: FixtureEditDialogProps) => {
  const { t } = useTranslation()
  const vm = useFixtureEditViewModel(fixtureId, onSaved)
  const { control } = vm.form

  const close = () => {
    if (!vm.isSaving) {
      onClose()
    }
  }

  return (
    <Dialog open onClose={close} maxWidth="sm" fullWidth>
      <Box component="form" noValidate onSubmit={(event: FormEvent) => void vm.save(event)}>
      <DialogTitle sx={{ fontWeight: 'fontWeightBold' }}>{t('fixtures.edit.title')}</DialogTitle>
      <DialogContent>
        {vm.isLoading && <LoadingState label={t('common.states.loading')} />}

        {vm.isLoadError && <Alert severity="error">{t('fixtures.edit.loadError')}</Alert>}
        {vm.saveError && (
          <FormAlert severity="error" sx={{ mb: 2 }}>
            {getErrorMessage(t, vm.saveError)}
          </FormAlert>
        )}

        {vm.fixture && (
          <>
            {vm.fixture.sync.externalProvider && !vm.fixture.sync.isManuallyEdited && (
              <Alert severity="warning" sx={{ mb: 2.5 }}>
                {t('fixtures.edit.lockWarning', { provider: vm.fixture.sync.externalProvider.displayName })}
              </Alert>
            )}
            <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2, pt: 1 }}>
              <Controller
                name="name"
                control={control}
                render={({ field, fieldState }) => (
                  <TextField
                    {...field}
                    size="small"
                    label={t('fixtures.form.name')}
                    required
                    error={!!fieldState.error}
                    helperText={fieldErrorText(t, fieldState.error?.message)}
                    slotProps={{ htmlInput: { maxLength: FIXTURE_NAME_MAX_LENGTH } }}
                  />
                )}
              />
              <Controller
                name="startDate"
                control={control}
                render={({ field, fieldState }) => (
                  <TextField
                    {...field}
                    type="datetime-local"
                    size="small"
                    label={t('fixtures.form.startDate')}
                    required
                    error={!!fieldState.error}
                    helperText={fieldErrorText(t, fieldState.error?.message)}
                    slotProps={{ inputLabel: { shrink: true } }}
                  />
                )}
              />
              <Controller
                name="venue"
                control={control}
                render={({ field }) => (
                  <FixtureVenueField
                    value={field.value}
                    options={vm.venueOptions}
                    isLoading={vm.isVenuesLoading}
                    helperText={t('fixtures.edit.venueHint')}
                    onChange={field.onChange}
                    onBlur={field.onBlur}
                    onOpen={vm.openVenuePicker}
                    onInputChange={vm.changeVenueInput}
                  />
                )}
              />
            </Box>
          </>
        )}
      </DialogContent>
      <DialogActions sx={{ px: 3, pb: 2 }}>
        <Button color="inherit" onClick={close} disabled={vm.isSaving}>
          {t('fixtures.form.close')}
        </Button>
        <Button type="submit" variant="contained" disableElevation loading={vm.isSaving} disabled={!vm.fixture}>
          {t('fixtures.edit.save')}
        </Button>
      </DialogActions>
      </Box>
    </Dialog>
  )
}
