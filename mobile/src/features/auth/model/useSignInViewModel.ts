// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation } from '@tanstack/react-query'
import { useForm } from 'react-hook-form'
import { Keyboard } from 'react-native'

import { type ApiError, toApiError } from '@/shared/api/apiError'
import { IdentityErrorCode } from '@/shared/api/generated/errors/identity/models'
import { useRetryCountdown } from '@/shared/hooks/useRetryCountdown'

import { useResendEmailConfirmation } from '../api/generated/authApi'
import { signIn } from '../session/authSession'
import { type SignInFormValues, signInFormSchema } from './authForms'

// ViewModel of the sign-in screen. Once signed in, the (auth) group is no longer allowed (see the root layout), so the
// modal closes on its own and the user is back on the screen that opened it.
export const useSignInViewModel = () => {
  const form = useForm<SignInFormValues>({
    resolver: zodResolver(signInFormSchema),
    defaultValues: { email: '', password: '' },
    mode: 'onTouched',
  })

  const mutation = useMutation<void, ApiError, SignInFormValues>({
    mutationFn: ({ email, password }) =>
      signIn(email, password).catch((error: unknown) => Promise.reject(toApiError(error))),
    // The token endpoint reports no field errors. Only a wrong password is typed again from scratch; after a network
    // failure, a rate limit or an unconfirmed address the same one is sent again.
    onError: (error) => {
      if (error.code === IdentityErrorCode.SignInInvalidCredentials) {
        form.resetField('password')
      }
    },
  })

  const resend = useResendEmailConfirmation()
  const failure = mutation.error ?? undefined
  const retrySecondsLeft = useRetryCountdown(failure?.kind === 'rateLimited' ? failure.retryAt : undefined)

  return {
    form,
    // Stays busy after success until the modal has closed.
    isSigningIn: mutation.isPending || mutation.isSuccess,
    retrySecondsLeft,
    failure,
    canResendConfirmation: failure?.code === IdentityErrorCode.SignInEmailNotConfirmed && !resend.isSuccess,
    isResending: resend.isPending,
    isConfirmationResent: resend.isSuccess,
    resendFailure: resend.error ?? undefined,
    // The address of the refused sign-in, as validated and trimmed by the form – not the field, which may have changed.
    resendConfirmation: () => {
      if (mutation.variables) {
        resend.mutate({ data: { email: mutation.variables.email } })
      }
    },
    signIn: form.handleSubmit((values) => {
      Keyboard.dismiss()
      resend.reset()
      mutation.mutate(values)
    }),
  }
}
