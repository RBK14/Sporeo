// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Controller } from 'react-hook-form'
import { createLink } from '@tanstack/react-router'
import {
  Box,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Link,
  MenuItem,
  TextField,
  Typography,
} from '@mui/material'

import { FormAlert } from '@/shared/components/FormAlert'
import { getErrorMessage } from '@/shared/i18n/errorMessage'
import { fieldErrorText } from '@/shared/utils/fieldErrorText'

import { LEAGUE_COUNTRY_MAX_LENGTH, LEAGUE_NAME_MAX_LENGTH } from '../model/leagueForm'
import { type LeagueDialogTarget } from '../model/leagues.types'
import { useLeagueFormViewModel } from '../model/useLeagueFormViewModel'

const RouterLink = createLink(Link)

interface LeagueFormDialogProps {
  // Edited when given, created otherwise.
  league?: LeagueDialogTarget
  onClose: () => void
  onSaved: () => void
}

// View of useLeagueFormViewModel – mounted only while the dialog is open.
export const LeagueFormDialog = ({ league, onClose, onSaved }: LeagueFormDialogProps) => {
  const { t } = useTranslation()
  const vm = useLeagueFormViewModel(league, onSaved)

  const close = () => {
    if (!vm.isSaving) {
      onClose()
    }
  }

  return (
    <Dialog open onClose={close} maxWidth="xs" fullWidth>
      <Box component="form" noValidate onSubmit={(event: FormEvent) => void vm.save(event)}>
        <DialogTitle sx={{ fontWeight: 'fontWeightBold' }}>
          {vm.isEdit ? t('leagues.edit.title') : t('leagues.create.title')}
        </DialogTitle>
        <DialogContent sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
          {vm.saveError && (
            <FormAlert severity="error">
              {getErrorMessage(t, vm.saveError)}
            </FormAlert>
          )}
          {league ? (
            // The API keeps the sport of a league.
            <Typography variant="body2" sx={{ color: 'text.secondary' }}>
              {t('leagues.form.sportOf', { sport: league.sportName })}
            </Typography>
          ) : (
            <Controller
              name="sportId"
              control={vm.form.control}
              render={({ field, fieldState }) => (
                <TextField
                  {...field}
                  select
                  autoFocus
                  fullWidth
                  size="small"
                  label={t('leagues.form.sport')}
                  required
                  error={!!fieldState.error}
                  helperText={fieldErrorText(t, fieldState.error?.message)}
                  sx={{ mt: 1 }}
                >
                  {vm.sportOptions.map((sport) => (
                    <MenuItem key={sport.id} value={sport.id}>
                      {sport.name}
                    </MenuItem>
                  ))}
                </TextField>
              )}
            />
          )}
          <Controller
            name="name"
            control={vm.form.control}
            render={({ field, fieldState }) => (
              <TextField
                {...field}
                autoFocus={vm.isEdit}
                fullWidth
                size="small"
                label={t('leagues.form.name')}
                required
                error={!!fieldState.error}
                helperText={fieldErrorText(t, fieldState.error?.message)}
                slotProps={{ htmlInput: { maxLength: LEAGUE_NAME_MAX_LENGTH } }}
              />
            )}
          />
          <Controller
            name="country"
            control={vm.form.control}
            render={({ field, fieldState }) => (
              <TextField
                {...field}
                fullWidth
                size="small"
                label={t('leagues.form.country')}
                error={!!fieldState.error}
                helperText={fieldErrorText(t, fieldState.error?.message)}
                slotProps={{ htmlInput: { maxLength: LEAGUE_COUNTRY_MAX_LENGTH } }}
              />
            )}
          />

          {league?.externalProvider && (
            <Typography variant="caption" component="p" sx={{ color: 'text.disabled' }}>
              {t('leagues.form.lockHint', { provider: league.externalProvider.displayName })}
            </Typography>
          )}
          {!vm.isEdit && (
            <Typography variant="caption" component="p" sx={{ color: 'text.disabled' }}>
              {t('leagues.form.importHint')}{' '}
              <RouterLink to="/catalog" underline="hover">
                {t('leagues.form.importLink')}
              </RouterLink>
            </Typography>
          )}
        </DialogContent>
        <DialogActions sx={{ px: 3, pb: 2 }}>
          <Button color="inherit" onClick={close} disabled={vm.isSaving}>
            {t('leagues.form.close')}
          </Button>
          <Button type="submit" variant="contained" disableElevation loading={vm.isSaving}>
            {vm.isEdit ? t('leagues.edit.save') : t('leagues.create.save')}
          </Button>
        </DialogActions>
      </Box>
    </Dialog>
  )
}
