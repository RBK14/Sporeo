// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'

import { getFormError, showFieldErrors } from '@/shared/api/formErrors'

import { useRequestPasswordReset } from '../api/generated/authApi'
import { type EmailFormValues, emailFormSchema } from './authForms'

// ViewModel of the "forgot password" page. The API answers the same whether the account exists or not, and so does
// the page.
export const useForgotPasswordViewModel = () => {
  const form = useForm<EmailFormValues>({
    resolver: zodResolver(emailFormSchema),
    defaultValues: { email: '' },
  })

  const mutation = useRequestPasswordReset()

  return {
    form,
    isSending: mutation.isPending,
    isSent: mutation.isSuccess,
    failure: getFormError(form, mutation.error),
    send: form.handleSubmit((data) => mutation.mutate({ data }, showFieldErrors(form))),
  }
}
