// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useState } from 'react'
import { type FieldValues } from 'react-hook-form'
import { TextInput } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { FormTextField } from './FormTextField'

type FormTextFieldProps<TValues extends FieldValues> = Parameters<typeof FormTextField<TValues>>[0]

interface PasswordFieldProps<TValues extends FieldValues> extends Omit<
  FormTextFieldProps<TValues>,
  'secureTextEntry' | 'autoComplete' | 'textContentType' | 'right'
> {
  // "current-password" on sign-in, "new-password" where a password is set (password managers suggest one).
  purpose: 'current-password' | 'new-password'
}

// A password field with a show/hide toggle, filled in by the password managers of iOS and Android.
export function PasswordField<TValues extends FieldValues>({ purpose, ...fieldProps }: PasswordFieldProps<TValues>) {
  const { t } = useTranslation()
  const [isVisible, setIsVisible] = useState(false)

  return (
    <FormTextField
      {...fieldProps}
      secureTextEntry={!isVisible}
      autoCapitalize="none"
      autoCorrect={false}
      autoComplete={purpose === 'new-password' ? 'new-password' : 'current-password'}
      textContentType={purpose === 'new-password' ? 'newPassword' : 'password'}
      right={
        <TextInput.Icon
          icon={isVisible ? 'eye-off-outline' : 'eye-outline'}
          onPress={() => setIsVisible((visible) => !visible)}
          accessibilityLabel={isVisible ? t('auth.form.hidePassword') : t('auth.form.showPassword')}
        />
      }
    />
  )
}
