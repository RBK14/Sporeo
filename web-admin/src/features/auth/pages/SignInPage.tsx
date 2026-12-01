// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Box, Button, Stack } from '@mui/material'

import { FormAlert } from '@/shared/components/FormAlert'
import { getErrorMessage } from '@/shared/i18n/errorMessage'

import { AuthLink } from '../components/AuthLink'
import { AuthPageHeader } from '../components/AuthPageHeader'
import { EmailField } from '../components/EmailField'
import { PasswordField } from '../components/PasswordField'
import { useSignInViewModel } from '../model/useSignInViewModel'

// View of useSignInViewModel.
export const SignInPage = () => {
  const { t } = useTranslation()
  const vm = useSignInViewModel()

  return (
    <>
      <AuthPageHeader title={t('auth.signIn.title')} description={t('auth.signIn.subtitle')} />

      <Stack component="form" noValidate spacing={2} sx={{ mt: 3 }} onSubmit={(event: FormEvent) => void vm.signIn(event)}>
        {vm.endReason && <FormAlert severity="info">{t(`auth.signIn.ended.${vm.endReason}`)}</FormAlert>}

        {vm.failure && (
          <FormAlert
            severity="error"
            hint={vm.retrySecondsLeft > 0 && t('auth.retryIn', { seconds: vm.retrySecondsLeft })}
            action={
              vm.canResendConfirmation && (
                <Button color="inherit" size="small" onClick={vm.resendConfirmation} loading={vm.isResending}>
                  {t('auth.signIn.resendConfirmation')}
                </Button>
              )
            }
          >
            {vm.failure === 'forbidden' ? t('auth.signIn.ended.forbidden') : getErrorMessage(t, vm.failure)}
          </FormAlert>
        )}

        {vm.isConfirmationResent && <FormAlert severity="success">{t('auth.signIn.confirmationSent')}</FormAlert>}
        {vm.resendFailure && <FormAlert severity="error">{getErrorMessage(t, vm.resendFailure)}</FormAlert>}

        <EmailField control={vm.form.control} name="email" autoFocus />
        <PasswordField
          control={vm.form.control}
          name="password"
          label={t('auth.form.password')}
          autoComplete="current-password"
        />

        <Button
          type="submit"
          variant="contained"
          size="large"
          disableElevation
          loading={vm.isSigningIn}
          disabled={vm.retrySecondsLeft > 0}
        >
          {t('auth.signIn.submit')}
        </Button>

        <Box sx={{ textAlign: 'center' }}>
          <AuthLink to="/forgot-password" variant="body2">
            {t('auth.signIn.forgotPassword')}
          </AuthLink>
        </Box>
      </Stack>
    </>
  )
}
