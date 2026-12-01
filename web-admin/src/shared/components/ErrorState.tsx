// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Alert, AlertTitle } from '@mui/material'

import { type ApiError } from '@/shared/api/apiError'
import { getErrorMessage } from '@/shared/i18n/errorMessage'

interface ErrorStateProps {
  title: string
  // A message of its own (e.g. a missing record); otherwise the message of the error, or a generic one.
  message?: string
  error?: ApiError
  // Ways out of the error, e.g. a retry button.
  action?: ReactNode
}

// Replaces the content that could not be loaded.
export const ErrorState = ({ title, message, error, action }: ErrorStateProps) => {
  const { t } = useTranslation()

  return (
    <Alert severity="error" variant="outlined" action={action}>
      <AlertTitle>{title}</AlertTitle>
      {message ?? (error ? getErrorMessage(t, error) : t('common.states.errorMessage'))}
    </Alert>
  )
}
