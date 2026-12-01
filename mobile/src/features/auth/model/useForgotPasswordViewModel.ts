// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Keyboard } from 'react-native'

import { getFormError, showFieldErrors } from '@/shared/api/formErrors'
import { useRetryCountdown } from '@/shared/hooks/useRetryCountdown'

import { useRequestPasswordReset } from '../api/generated/authApi'
import { type EmailFormValues, emailFormSchema } from './authForms'

// ViewModel of the "forgot password" screen. The API answers the same whether the account exists or not, and so does
// the screen. The link in the e-mail opens the web page that sets the new password.
export const useForgotPasswordViewModel = () => {
  const form = useForm<EmailFormValues>({
    resolver: zodResolver(emailFormSchema),
    defaultValues: { email: '' },
    mode: 'onTouched',
  })

  const mutation = useRequestPasswordReset()
  const error = mutation.error
  const retrySecondsLeft = useRetryCountdown(error?.kind === 'rateLimited' ? error.retryAt : undefined)

  return {
    form,
    isSending: mutation.isPending,
    isSent: mutation.isSuccess,
    retrySecondsLeft,
    failure: getFormError(form, error),
    send: form.handleSubmit((data) => {
      Keyboard.dismiss()
      mutation.mutate({ data }, showFieldErrors(form))
    }),
  }
}
