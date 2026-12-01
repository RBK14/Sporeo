// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useRef } from 'react'
import { Button, HelperText } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { FormErrorBanner } from '@/shared/components/FormErrorBanner'

import { AuthNotice } from '../components/AuthNotice'
import { AuthScreenLayout } from '../components/AuthScreenLayout'
import { AuthSwitchLink } from '../components/AuthSwitchLink'
import { EmailField } from '../components/EmailField'
import { FormTextField, type FormTextInputRef } from '../components/FormTextField'
import { PasswordField } from '../components/PasswordField'
import { SubmitButton } from '../components/SubmitButton'
import { useGoToSignIn } from '../model/useGoToSignIn'
import { useRegisterViewModel } from '../model/useRegisterViewModel'

// View of useRegisterViewModel.
export function RegisterScreen() {
  const { t } = useTranslation()
  const vm = useRegisterViewModel()
  const emailRef = useRef<FormTextInputRef>(null)
  const passwordRef = useRef<FormTextInputRef>(null)
  const confirmPasswordRef = useRef<FormTextInputRef>(null)
  const submit = () => void vm.register()
  const goToSignIn = useGoToSignIn()

  const renderContent = () => {
    if (vm.outcome === 'confirmEmail') {
      return (
        <AuthNotice
          icon="email-check-outline"
          title={t('auth.register.confirmEmail.title')}
          message={t('auth.register.confirmEmail.body', { email: vm.email })}
        >
          {vm.isConfirmationResent ? (
            <HelperText type="info" visible>
              {t('auth.signIn.confirmationSent')}
            </HelperText>
          ) : (
            <Button mode="outlined" onPress={vm.resendConfirmation} loading={vm.isResending}>
              {t('auth.signIn.resendConfirmation')}
            </Button>
          )}
          <FormErrorBanner error={vm.resendFailure} />
          <Button mode="contained" onPress={goToSignIn}>
            {t('auth.register.signIn')}
          </Button>
        </AuthNotice>
      )
    }

    if (vm.outcome === 'created') {
      return (
        <AuthNotice
          icon="account-check-outline"
          title={t('auth.register.created.title')}
          message={t('auth.register.created.body')}
        >
          <Button mode="contained" onPress={goToSignIn}>
            {t('auth.register.signIn')}
          </Button>
        </AuthNotice>
      )
    }

    return (
      <>
        <FormErrorBanner error={vm.failure} />

        <FormTextField
          control={vm.form.control}
          name="displayName"
          label={t('auth.form.displayName')}
          helperText={t('auth.form.displayNameHint')}
          autoCapitalize="words"
          autoComplete="nickname"
          textContentType="nickname"
          returnKeyType="next"
          submitBehavior="submit"
          onSubmitEditing={() => emailRef.current?.focus()}
        />
        <EmailField
          control={vm.form.control}
          name="email"
          inputRef={emailRef}
          returnKeyType="next"
          submitBehavior="submit"
          onSubmitEditing={() => passwordRef.current?.focus()}
        />
        <PasswordField
          control={vm.form.control}
          name="password"
          label={t('auth.form.password')}
          helperText={t('auth.form.passwordHint')}
          purpose="new-password"
          inputRef={passwordRef}
          returnKeyType="next"
          submitBehavior="submit"
          onSubmitEditing={() => confirmPasswordRef.current?.focus()}
        />
        <PasswordField
          control={vm.form.control}
          name="confirmPassword"
          label={t('auth.form.confirmPassword')}
          purpose="new-password"
          inputRef={confirmPasswordRef}
          returnKeyType="go"
          onSubmitEditing={submit}
        />

        <SubmitButton
          label={t('auth.register.submit')}
          onPress={submit}
          isBusy={vm.isRegistering}
          retrySecondsLeft={vm.retrySecondsLeft}
        />
      </>
    )
  }

  return (
    <AuthScreenLayout
      title={t('auth.register.title')}
      subtitle={t('auth.register.subtitle')}
      footer={
        vm.outcome === null && (
          <AuthSwitchLink
            question={t('auth.register.hasAccount')}
            action={t('auth.register.signIn')}
            onPress={goToSignIn}
          />
        )
      }
    >
      {renderContent()}
    </AuthScreenLayout>
  )
}
