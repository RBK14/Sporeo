// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type FormEvent, useCallback } from 'react'
import { useTranslation } from 'react-i18next'
import { getRouteApi } from '@tanstack/react-router'
import { Box, Button, Stack } from '@mui/material'

import { FormAlert } from '@/shared/components/FormAlert'
import { getErrorMessage } from '@/shared/i18n/errorMessage'

import { AuthLink } from '../components/AuthLink'
import { AuthPageHeader } from '../components/AuthPageHeader'
import { PasswordField } from '../components/PasswordField'
import { useResetPasswordViewModel } from '../model/useResetPasswordViewModel'

const routeApi = getRouteApi('/_public/reset-password')

// View of useResetPasswordViewModel – the page the password reset e-mail links to.
export const ResetPasswordPage = () => {
  const { t } = useTranslation()
  const search = routeApi.useSearch()
  const navigate = routeApi.useNavigate()
  const clearSearch = useCallback(() => void navigate({ search: {}, replace: true }), [navigate])
  const vm = useResetPasswordViewModel(search, clearSearch)

  return (
    <>
      <AuthPageHeader
        title={t('auth.resetPassword.title')}
        description={vm.step === 'form' ? t('auth.resetPassword.description') : undefined}
      />

      {vm.step === 'invalidLink' && (
        <FormAlert
          severity="warning"
          sx={{ mt: 3 }}
          action={
            <AuthLink
              to="/forgot-password"
              variant="body2"
              color="inherit"
              sx={{ ml: 1, fontWeight: 'fontWeightMedium' }}
            >
              {t('auth.resetPassword.requestNew')}
            </AuthLink>
          }
        >
          {t('auth.resetPassword.invalidLink')}
        </FormAlert>
      )}

      {vm.step === 'done' && (
        <FormAlert severity="success" sx={{ mt: 3 }}>
          {t('auth.resetPassword.success')}
        </FormAlert>
      )}

      {vm.step === 'form' && (
        <Stack component="form" noValidate spacing={2} sx={{ mt: 3 }} onSubmit={(event: FormEvent) => void vm.save(event)}>
          {vm.failure && <FormAlert severity="error">{getErrorMessage(t, vm.failure)}</FormAlert>}
          <PasswordField
            control={vm.form.control}
            name="newPassword"
            label={t('auth.form.newPassword')}
            autoComplete="new-password"
            helperText={t('auth.form.errors.passwordRules')}
          />
          <PasswordField
            control={vm.form.control}
            name="confirmPassword"
            label={t('auth.form.confirmPassword')}
            autoComplete="new-password"
          />
          <Button type="submit" variant="contained" size="large" disableElevation loading={vm.isSaving}>
            {t('auth.resetPassword.submit')}
          </Button>
        </Stack>
      )}

      <Box sx={{ mt: 2, textAlign: 'center' }}>
        <AuthLink to="/login" variant="body2">
          {t('auth.backToSignIn')}
        </AuthLink>
      </Box>
    </>
  )
}
