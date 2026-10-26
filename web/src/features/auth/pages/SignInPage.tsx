import { type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Alert, Box, Button, Stack } from '@mui/material'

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
        {vm.endReason && <Alert severity="info">{t(`auth.signIn.ended.${vm.endReason}`)}</Alert>}

        {vm.failure && (
          <Alert
            severity="error"
            action={
              vm.canResendConfirmation && (
                <Button color="inherit" size="small" onClick={vm.resendConfirmation} loading={vm.isResending}>
                  {t('auth.signIn.resendConfirmation')}
                </Button>
              )
            }
          >
            {t(`auth.signIn.failures.${vm.failure}`)}
            {vm.retrySecondsLeft > 0 && ` ${t('auth.retryIn', { seconds: vm.retrySecondsLeft })}`}
          </Alert>
        )}

        {vm.isConfirmationResent && <Alert severity="success">{t('auth.signIn.confirmationSent')}</Alert>}
        {vm.resendFailure && <Alert severity="error">{t(`auth.requestFailures.${vm.resendFailure}`)}</Alert>}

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
