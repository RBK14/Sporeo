// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { type Control, Controller, type FieldValues, type Path } from 'react-hook-form'
import { TextField } from '@mui/material'

import { fieldErrorText } from '@/shared/utils/fieldErrorText'

interface EmailFieldProps<TValues extends FieldValues> {
  control: Control<TValues>
  name: Path<TValues>
  autoFocus?: boolean
}

// The e-mail field of the auth forms; autocomplete "username" lets password managers pair it with the password.
export const EmailField = <TValues extends FieldValues>({ control, name, autoFocus }: EmailFieldProps<TValues>) => {
  const { t } = useTranslation()

  return (
    <Controller
      name={name}
      control={control}
      render={({ field, fieldState }) => (
        <TextField
          {...field}
          autoFocus={autoFocus}
          fullWidth
          type="email"
          autoComplete="username"
          label={t('auth.form.email')}
          required
          error={!!fieldState.error}
          helperText={fieldErrorText(t, fieldState.error?.message)}
        />
      )}
    />
  )
}
