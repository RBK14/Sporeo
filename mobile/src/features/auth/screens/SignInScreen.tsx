// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { router } from 'expo-router'
import { useRef } from 'react'
import { StyleSheet } from 'react-native'
import { Button, HelperText } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { FormErrorBanner } from '@/shared/components/FormErrorBanner'

import { AuthScreenLayout } from '../components/AuthScreenLayout'
import { AuthSwitchLink } from '../components/AuthSwitchLink'
import { EmailField } from '../components/EmailField'
import { type FormTextInputRef } from '../components/FormTextField'
import { PasswordField } from '../components/PasswordField'
import { SubmitButton } from '../components/SubmitButton'
import { authHrefs } from '../model/authRoutes'
import { useSignInViewModel } from '../model/useSignInViewModel'

// View of useSignInViewModel.
export function SignInScreen() {
  const { t } = useTranslation()
  const vm = useSignInViewModel()
  const passwordRef = useRef<FormTextInputRef>(null)
  const submit = () => void vm.signIn()

  return (
    <AuthScreenLayout
      title={t('auth.signIn.title')}
      subtitle={t('auth.signIn.subtitle')}
      footer={
        <AuthSwitchLink
          question={t('auth.signIn.noAccount')}
          action={t('auth.signIn.register')}
          onPress={() => router.replace(authHrefs.register)}
        />
      }
    >
      <FormErrorBanner error={vm.failure} />

      {vm.canResendConfirmation && (
        <Button mode="outlined" icon="email-fast-outline" onPress={vm.resendConfirmation} loading={vm.isResending}>
          {t('auth.signIn.resendConfirmation')}
        </Button>
      )}
      {vm.isConfirmationResent && (
        <HelperText type="info" visible>
          {t('auth.signIn.confirmationSent')}
        </HelperText>
      )}
      <FormErrorBanner error={vm.resendFailure} />

      <EmailField
        control={vm.form.control}
        name="email"
        returnKeyType="next"
        submitBehavior="submit"
        onSubmitEditing={() => passwordRef.current?.focus()}
      />
      <PasswordField
        control={vm.form.control}
        name="password"
        label={t('auth.form.password')}
        purpose="current-password"
        inputRef={passwordRef}
        returnKeyType="go"
        onSubmitEditing={submit}
      />

      <Button mode="text" compact style={styles.forgotPassword} onPress={() => router.push(authHrefs.forgotPassword)}>
        {t('auth.signIn.forgotPassword')}
      </Button>

      <SubmitButton
        label={t('auth.signIn.submit')}
        onPress={submit}
        isBusy={vm.isSigningIn}
        retrySecondsLeft={vm.retrySecondsLeft}
      />
    </AuthScreenLayout>
  )
}

const styles = StyleSheet.create({
  forgotPassword: {
    alignSelf: 'flex-end',
    marginTop: -6,
  },
})
