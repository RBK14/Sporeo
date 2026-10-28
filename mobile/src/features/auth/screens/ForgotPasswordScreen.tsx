import { router } from 'expo-router'
import { Button } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { FormErrorBanner } from '@/shared/components/FormErrorBanner'

import { AuthNotice } from '../components/AuthNotice'
import { AuthScreenLayout } from '../components/AuthScreenLayout'
import { AuthSwitchLink } from '../components/AuthSwitchLink'
import { EmailField } from '../components/EmailField'
import { SubmitButton } from '../components/SubmitButton'
import { authHrefs } from '../model/authRoutes'
import { useForgotPasswordViewModel } from '../model/useForgotPasswordViewModel'

// View of useForgotPasswordViewModel.
export function ForgotPasswordScreen() {
  const { t } = useTranslation()
  const vm = useForgotPasswordViewModel()
  const submit = () => void vm.send()
  const goToSignIn = () => router.replace(authHrefs.signIn)

  return (
    <AuthScreenLayout
      title={t('auth.forgotPassword.title')}
      subtitle={t('auth.forgotPassword.subtitle')}
      footer={!vm.isSent && <AuthSwitchLink action={t('auth.forgotPassword.backToSignIn')} onPress={goToSignIn} />}
    >
      {vm.isSent ? (
        <AuthNotice
          icon="email-fast-outline"
          title={t('auth.forgotPassword.sent.title')}
          message={t('auth.forgotPassword.sent.body')}
        >
          <Button mode="contained" onPress={goToSignIn}>
            {t('auth.forgotPassword.backToSignIn')}
          </Button>
        </AuthNotice>
      ) : (
        <>
          <FormErrorBanner error={vm.failure} />
          <EmailField control={vm.form.control} name="email" returnKeyType="send" onSubmitEditing={submit} />
          <SubmitButton
            label={t('auth.forgotPassword.submit')}
            onPress={submit}
            isBusy={vm.isSending}
            retrySecondsLeft={vm.retrySecondsLeft}
          />
        </>
      )}
    </AuthScreenLayout>
  )
}
