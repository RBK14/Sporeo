// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Alert, Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, MenuItem, TextField } from '@mui/material'

import { FormAlert } from '@/shared/components/FormAlert'
import { getErrorMessage } from '@/shared/i18n/errorMessage'
import { type ApiError } from '@/shared/api/apiError'

import { getManualStatusTargets } from '../model/fixtureActions'
import { type FixtureDialogTarget } from '../model/fixtures.types'

interface FixtureStatusDialogProps {
  fixture: FixtureDialogTarget
  isPending: boolean
  error?: ApiError
  onClose: () => void
  onConfirm: (status: string) => void
}

// Changes the status of a fixture manually. Mounted only while open, so it always starts from the current status.
export const FixtureStatusDialog = ({ fixture, isPending, error, onClose, onConfirm }: FixtureStatusDialogProps) => {
  const { t } = useTranslation()
  const [status, setStatus] = useState(fixture.status)
  const options = getManualStatusTargets(fixture.status)

  return (
    <Dialog open onClose={onClose} maxWidth="xs" fullWidth>
      <DialogTitle sx={{ fontWeight: 'fontWeightBold' }}>{t('fixtures.statusChange.title')}</DialogTitle>
      <DialogContent>
        {error && (
          <FormAlert severity="error" sx={{ mb: 2 }}>
            {getErrorMessage(t, error)}
          </FormAlert>
        )}
        <Box sx={{ pt: 1 }}>
          <TextField
            select
            fullWidth
            size="small"
            label={t('fixtures.statusChange.label')}
            value={status}
            disabled={isPending}
            onChange={(event) => setStatus(event.target.value)}
          >
            {options.map((option) => (
              <MenuItem key={option} value={option}>
                {t(`common.fixtureStatus.${option}`)}
              </MenuItem>
            ))}
          </TextField>
        </Box>
        {fixture.externalProvider && (
          <Alert severity="warning" sx={{ mt: 2 }}>
            {t('fixtures.statusChange.lockWarning', { provider: fixture.externalProvider.displayName })}
          </Alert>
        )}
        {status === 'Finished' && status !== fixture.status && (
          <Alert severity="info" sx={{ mt: 2 }}>
            {t('fixtures.statusChange.finishedWarning')}
          </Alert>
        )}
      </DialogContent>
      <DialogActions sx={{ px: 3, pb: 2 }}>
        <Button color="inherit" onClick={onClose} disabled={isPending}>
          {t('fixtures.confirm.back')}
        </Button>
        <Button
          variant="contained"
          disableElevation
          onClick={() => onConfirm(status)}
          loading={isPending}
          disabled={status === fixture.status}
        >
          {t('fixtures.statusChange.confirm')}
        </Button>
      </DialogActions>
    </Dialog>
  )
}
