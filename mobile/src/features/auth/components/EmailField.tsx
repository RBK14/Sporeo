// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type FieldValues } from 'react-hook-form'
import { useTranslation } from 'react-i18next'

import { FormTextField } from './FormTextField'

type FormTextFieldProps<TValues extends FieldValues> = Parameters<typeof FormTextField<TValues>>[0]

// The e-mail field of the auth forms. It is the sign-in name, so password managers pair it with the password.
export function EmailField<TValues extends FieldValues>(props: Omit<FormTextFieldProps<TValues>, 'label'>) {
  const { t } = useTranslation()

  return (
    <FormTextField
      label={t('auth.form.email')}
      keyboardType="email-address"
      autoCapitalize="none"
      autoCorrect={false}
      autoComplete="email"
      textContentType="username"
      {...props}
    />
  )
}
