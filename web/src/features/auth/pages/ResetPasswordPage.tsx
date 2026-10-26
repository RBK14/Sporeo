import { type FormEvent, useCallback } from 'react'
import { useTranslation } from 'react-i18next'
import { getRouteApi } from '@tanstack/react-router'
import { Alert, Box, Button, Stack } from '@mui/material'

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
        <Alert
          severity="warning"
          sx={{ mt: 3 }}
          action={
            <AuthLink to="/forgot-password" variant="body2" color="inherit">
              {t('auth.resetPassword.requestNew')}
            </AuthLink>
          }
        >
          {t('auth.resetPassword.invalidLink')}
        </Alert>
      )}

      {vm.step === 'done' && (
        <Alert severity="success" sx={{ mt: 3 }}>
          {t('auth.resetPassword.success')}
        </Alert>
      )}

      {vm.step === 'form' && (
        <Stack component="form" noValidate spacing={2} sx={{ mt: 3 }} onSubmit={(event: FormEvent) => void vm.save(event)}>
          {vm.failure && <Alert severity="error">{t(`auth.requestFailures.${vm.failure}`)}</Alert>}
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
