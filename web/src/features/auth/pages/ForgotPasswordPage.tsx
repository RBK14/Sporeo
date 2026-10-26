import { type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Alert, Box, Button, Stack } from '@mui/material'

import { AuthLink } from '../components/AuthLink'
import { AuthPageHeader } from '../components/AuthPageHeader'
import { EmailField } from '../components/EmailField'
import { useForgotPasswordViewModel } from '../model/useForgotPasswordViewModel'

// View of useForgotPasswordViewModel.
export const ForgotPasswordPage = () => {
  const { t } = useTranslation()
  const vm = useForgotPasswordViewModel()

  return (
    <>
      <AuthPageHeader title={t('auth.forgotPassword.title')} description={t('auth.forgotPassword.description')} />

      {vm.isSent ? (
        <Alert severity="success" sx={{ mt: 3 }}>
          {t('auth.forgotPassword.sent')}
        </Alert>
      ) : (
        <Stack component="form" noValidate spacing={2} sx={{ mt: 3 }} onSubmit={(event: FormEvent) => void vm.send(event)}>
          {vm.failure && <Alert severity="error">{t(`auth.requestFailures.${vm.failure}`)}</Alert>}
          <EmailField control={vm.form.control} name="email" autoFocus />
          <Button type="submit" variant="contained" size="large" disableElevation loading={vm.isSending}>
            {t('auth.forgotPassword.submit')}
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
