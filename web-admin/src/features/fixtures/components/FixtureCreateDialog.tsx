// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Controller } from 'react-hook-form'
import { Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, MenuItem, TextField } from '@mui/material'

import { FormAlert } from '@/shared/components/FormAlert'
import { getErrorMessage } from '@/shared/i18n/errorMessage'
import { fieldErrorText } from '@/shared/utils/fieldErrorText'

import { FIXTURE_NAME_MAX_LENGTH } from '../model/fixtureEditForm'
import { useFixtureCreateViewModel } from '../model/useFixtureCreateViewModel'
import { FixtureVenueField } from './FixtureVenueField'

interface FixtureCreateDialogProps {
  onClose: () => void
  onCreated: () => void
}

// View of useFixtureCreateViewModel – mounted only while the dialog is open.
export const FixtureCreateDialog = ({ onClose, onCreated }: FixtureCreateDialogProps) => {
  const { t } = useTranslation()
  const vm = useFixtureCreateViewModel(onCreated)
  const { control } = vm.form

  // Without a known code, a missing record or a conflict concerns the selected sport, league, season or venue – the
  // fixture does not exist yet.
  const selectionGone = t('fixtures.create.selectionGone')
  const close = () => {
    if (!vm.isSaving) {
      onClose()
    }
  }

  return (
    <Dialog open onClose={close} maxWidth="sm" fullWidth>
      <Box component="form" noValidate onSubmit={(event: FormEvent) => void vm.save(event)}>
        <DialogTitle sx={{ fontWeight: 'fontWeightBold' }}>{t('fixtures.create.title')}</DialogTitle>
        <DialogContent>
          {vm.saveError && (
            <FormAlert severity="error" sx={{ mb: 2 }}>
              {getErrorMessage(t, vm.saveError, { notFound: selectionGone, conflict: selectionGone })}
            </FormAlert>
          )}
          <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2, pt: 1 }}>
            <Controller
              name="sportId"
              control={control}
              render={({ field, fieldState }) => (
                <TextField
                  select
                  size="small"
                  label={t('fixtures.create.sport')}
                  required
                  value={field.value}
                  onChange={(event) => vm.changeSport(event.target.value)}
                  onBlur={field.onBlur}
                  error={!!fieldState.error}
                  helperText={fieldErrorText(t, fieldState.error?.message)}
                >
                  {vm.sports.map((sport) => (
                    <MenuItem key={sport.id} value={sport.id}>
                      {sport.name}
                    </MenuItem>
                  ))}
                </TextField>
              )}
            />
            <Controller
              name="leagueId"
              control={control}
              render={({ field }) => (
                <TextField
                  select
                  size="small"
                  label={t('fixtures.create.league')}
                  value={field.value}
                  disabled={!vm.isLeagueEnabled}
                  onChange={(event) => vm.changeLeague(event.target.value)}
                  onBlur={field.onBlur}
                >
                  <MenuItem value="">{t('fixtures.create.none')}</MenuItem>
                  {vm.leagues.map((league) => (
                    <MenuItem key={league.id} value={league.id}>
                      {league.name}
                    </MenuItem>
                  ))}
                </TextField>
              )}
            />
            <Controller
              name="seasonId"
              control={control}
              render={({ field }) => (
                <TextField
                  select
                  size="small"
                  label={t('fixtures.create.season')}
                  value={field.value}
                  disabled={!vm.isSeasonEnabled}
                  onChange={field.onChange}
                  onBlur={field.onBlur}
                >
                  <MenuItem value="">{t('fixtures.create.none')}</MenuItem>
                  {vm.seasons.map((season) => (
                    <MenuItem key={season.id} value={season.id}>
                      {season.isCurrent ? `${season.name} (${t('fixtures.filters.currentSeason')})` : season.name}
                    </MenuItem>
                  ))}
                </TextField>
              )}
            />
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
                  onChange={field.onChange}
                  onBlur={field.onBlur}
                  onOpen={vm.openVenuePicker}
                  onInputChange={vm.changeVenueInput}
                />
              )}
            />
          </Box>
        </DialogContent>
        <DialogActions sx={{ px: 3, pb: 2 }}>
          <Button color="inherit" onClick={close} disabled={vm.isSaving}>
            {t('fixtures.form.close')}
          </Button>
          <Button type="submit" variant="contained" disableElevation loading={vm.isSaving}>
            {t('fixtures.create.save')}
          </Button>
        </DialogActions>
      </Box>
    </Dialog>
  )
}
