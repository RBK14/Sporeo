// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { type Control, Controller, type FieldValues, type Path } from 'react-hook-form'
import { TextField } from '@mui/material'

import { fieldErrorText } from '@/shared/utils/fieldErrorText'

interface PasswordFieldProps<TValues extends FieldValues> {
  control: Control<TValues>
  name: Path<TValues>
  label: string
  // "current-password" on sign-in, "new-password" where a password is set (password managers suggest one).
  autoComplete: 'current-password' | 'new-password'
  helperText?: string
}

export const PasswordField = <TValues extends FieldValues>({
  control,
  name,
  label,
  autoComplete,
  helperText,
}: PasswordFieldProps<TValues>) => {
  const { t } = useTranslation()

  return (
    <Controller
      name={name}
      control={control}
      render={({ field, fieldState }) => (
        <TextField
          {...field}
          fullWidth
          type="password"
          autoComplete={autoComplete}
          label={label}
          required
          error={!!fieldState.error}
          helperText={
            fieldErrorText(t, fieldState.error?.message) ?? helperText
          }
        />
      )}
    />
  )
}
