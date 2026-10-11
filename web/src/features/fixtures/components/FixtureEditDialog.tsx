import { type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Controller } from 'react-hook-form'
import {
  Alert,
  Autocomplete,
  Box,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  TextField,
} from '@mui/material'

import { LoadingState } from '@/shared/components/LoadingState'

import { FIXTURE_NAME_MAX_LENGTH, type FixtureEditErrorKey } from '../model/fixtureEditForm'
import { useFixtureEditViewModel } from '../model/useFixtureEditViewModel'
import { getVenueOptionLabel, withSelectedVenue } from '../model/venueOption'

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

  const errorText = (message?: string) => message && t(`fixtures.edit.errors.${message as FixtureEditErrorKey}`)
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

        {vm.fixture && (
          <>
            {vm.fixture.sync.externalProvider && !vm.fixture.sync.isManuallyEdited && (
              <Alert severity="warning" sx={{ mb: 2.5 }}>
                {t('fixtures.edit.lockWarning', { provider: vm.fixture.sync.externalProvider.name })}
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
                    label={t('fixtures.edit.name')}
                    required
                    error={!!fieldState.error}
                    helperText={errorText(fieldState.error?.message)}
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
                    label={t('fixtures.edit.startDate')}
                    required
                    error={!!fieldState.error}
                    helperText={errorText(fieldState.error?.message)}
                    slotProps={{ inputLabel: { shrink: true } }}
                  />
                )}
              />
              <Controller
                name="venue"
                control={control}
                render={({ field }) => (
                  <Autocomplete
                    size="small"
                    options={withSelectedVenue(vm.venueOptions, field.value)}
                    value={field.value}
                    loading={vm.isVenuesLoading}
                    onOpen={vm.openVenuePicker}
                    // The API already filters by the typed text.
                    filterOptions={(options) => options}
                    getOptionLabel={getVenueOptionLabel}
                    isOptionEqualToValue={(option, value) => option.id === value.id}
                    onChange={(_, venue) => field.onChange(venue)}
                    onBlur={field.onBlur}
                    onInputChange={(_, text, reason) => {
                      if (reason === 'input') {
                        vm.changeVenueInput(text)
                      }
                    }}
                    noOptionsText={t('fixtures.filters.noOptions')}
                    renderInput={(params) => (
                      <TextField {...params} label={t('fixtures.edit.venue')} helperText={t('fixtures.edit.venueHint')} />
                    )}
                  />
                )}
              />
            </Box>
          </>
        )}

        {vm.saveError && (
          <Alert severity="error" sx={{ mt: 2 }}>
            {t(`fixtures.problems.${vm.saveError}`)}
          </Alert>
        )}
      </DialogContent>
      <DialogActions sx={{ px: 3, pb: 2 }}>
        <Button color="inherit" onClick={close} disabled={vm.isSaving}>
          {t('fixtures.edit.close')}
        </Button>
        <Button type="submit" variant="contained" disableElevation loading={vm.isSaving} disabled={!vm.fixture}>
          {t('fixtures.edit.save')}
        </Button>
      </DialogActions>
      </Box>
    </Dialog>
  )
}
