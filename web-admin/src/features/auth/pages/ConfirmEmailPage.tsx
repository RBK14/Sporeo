// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type FormEvent, useCallback } from 'react'
import { useTranslation } from 'react-i18next'
import { getRouteApi } from '@tanstack/react-router'
import { Box, Button, Stack } from '@mui/material'

import { FormAlert } from '@/shared/components/FormAlert'
import { LoadingState } from '@/shared/components/LoadingState'
import { getErrorMessage } from '@/shared/i18n/errorMessage'

import { AuthLink } from '../components/AuthLink'
import { AuthPageHeader } from '../components/AuthPageHeader'
import { EmailField } from '../components/EmailField'
import { useConfirmEmailViewModel } from '../model/useConfirmEmailViewModel'

const routeApi = getRouteApi('/_public/confirm-email')

// View of useConfirmEmailViewModel – the page the confirmation e-mail links to.
export const ConfirmEmailPage = () => {
  const { t } = useTranslation()
  const search = routeApi.useSearch()
  const navigate = routeApi.useNavigate()
  const clearSearch = useCallback(() => void navigate({ search: {}, replace: true }), [navigate])
  const vm = useConfirmEmailViewModel(search, clearSearch)

  return (
    <>
      <AuthPageHeader title={t('auth.confirmEmail.title')} />

      {vm.step === 'pending' && <LoadingState label={t('auth.confirmEmail.pending')} />}

      {vm.step === 'confirmed' && (
        <FormAlert severity="success" sx={{ mt: 3 }}>
          {t('auth.confirmEmail.success')}
        </FormAlert>
      )}

      {vm.step === 'failed' && vm.confirmationFailure && (
        <FormAlert
          severity="error"
          sx={{ mt: 3 }}
          hint={vm.retrySecondsLeft > 0 && t('auth.retryIn', { seconds: vm.retrySecondsLeft })}
          action={
            <Button color="inherit" size="small" onClick={vm.retry} disabled={vm.retrySecondsLeft > 0}>
              {t('auth.confirmEmail.retry')}
            </Button>
          }
        >
          {getErrorMessage(t, vm.confirmationFailure)}
        </FormAlert>
      )}

      {vm.step === 'invalidLink' &&
        (vm.isResent ? (
          <FormAlert severity="success" sx={{ mt: 3 }}>
            {t('auth.confirmEmail.resendSent')}
          </FormAlert>
        ) : (
          <Stack
            component="form"
            noValidate
            spacing={2}
            sx={{ mt: 3 }}
            onSubmit={(event: FormEvent) => void vm.resend(event)}
          >
            <FormAlert severity="warning">{t('auth.confirmEmail.invalidLink')}</FormAlert>
            {vm.resendFailure && <FormAlert severity="error">{getErrorMessage(t, vm.resendFailure)}</FormAlert>}
            <EmailField control={vm.resendForm.control} name="email" />
            <Button type="submit" variant="contained" size="large" disableElevation loading={vm.isResending}>
              {t('auth.confirmEmail.resendSubmit')}
            </Button>
          </Stack>
        ))}

      <Box sx={{ mt: 2, textAlign: 'center' }}>
        <AuthLink to="/login" variant="body2">
          {t('auth.backToSignIn')}
        </AuthLink>
      </Box>
    </>
  )
}
