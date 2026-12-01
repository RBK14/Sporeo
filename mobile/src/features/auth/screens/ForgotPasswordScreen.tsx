// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { Button } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { FormErrorBanner } from '@/shared/components/FormErrorBanner'

import { AuthNotice } from '../components/AuthNotice'
import { AuthScreenLayout } from '../components/AuthScreenLayout'
import { AuthSwitchLink } from '../components/AuthSwitchLink'
import { EmailField } from '../components/EmailField'
import { SubmitButton } from '../components/SubmitButton'
import { useForgotPasswordViewModel } from '../model/useForgotPasswordViewModel'
import { useGoToSignIn } from '../model/useGoToSignIn'

// View of useForgotPasswordViewModel.
export function ForgotPasswordScreen() {
  const { t } = useTranslation()
  const vm = useForgotPasswordViewModel()
  const submit = () => void vm.send()
  const goToSignIn = useGoToSignIn()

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
