// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation } from '@tanstack/react-query'
import { useRef } from 'react'
import { useForm } from 'react-hook-form'
import { Keyboard } from 'react-native'

import { type ApiError, type ApiErrorKind, toApiError } from '@/shared/api/apiError'
import { applyFieldErrors, getFormError } from '@/shared/api/formErrors'
import { IdentityErrorCode } from '@/shared/api/generated/errors/identity/models'
import { useRetryCountdown } from '@/shared/hooks/useRetryCountdown'

import { registerUser, useResendEmailConfirmation } from '../api/generated/authApi'
import { signIn } from '../session/authSession'
import { type RegisterFormValues, registerFormSchema } from './authForms'

// How a sign-up ended. The account exists in every case; only 'signedIn' has a session (and closes the modal).
// 'confirmEmail' while the Identity service requires a confirmed address, 'created' when the sign-in right after the
// sign-up failed for another reason – the user signs in by hand then.
export type RegisterOutcome = 'signedIn' | 'confirmEmail' | 'created'

// Failures after which the server may still have created the account.
const UNSURE_KINDS: readonly ApiErrorKind[] = ['network', 'timeout', 'unavailable', 'server']

// ViewModel of the sign-up screen: creates the account and signs it in with the same credentials, since the sign-up
// itself issues no tokens.
export const useRegisterViewModel = () => {
  const form = useForm<RegisterFormValues>({
    resolver: zodResolver(registerFormSchema),
    defaultValues: { displayName: '', email: '', password: '', confirmPassword: '' },
    mode: 'onTouched',
  })

  // The previous attempt got no clear answer (no connection, a timeout, a 5xx): the account may have been created anyway.
  const wasLastAttemptUnsure = useRef(false)

  const signInAfterSignUp = async (email: string, password: string): Promise<RegisterOutcome> => {
    try {
      await signIn(email, password)
      return 'signedIn'
    } catch (error) {
      return toApiError(error).code === IdentityErrorCode.SignInEmailNotConfirmed ? 'confirmEmail' : 'created'
    }
  }

  const mutation = useMutation<RegisterOutcome, ApiError, RegisterFormValues>({
    mutationFn: async ({ displayName, email, password }) => {
      try {
        await registerUser({ displayName, email, password })
      } catch (error) {
        const apiError = toApiError(error)

        // The address taken by the account the unsure attempt created: signing in with the same password finishes the
        // sign-up. Not tried otherwise, so a mistyped address never counts towards the lockout of someone else's account.
        if (wasLastAttemptUnsure.current && apiError.code === IdentityErrorCode.AccountEmailTaken) {
          const outcome = await signInAfterSignUp(email, password)

          if (outcome !== 'created') {
            return outcome
          }
        }

        throw apiError
      }

      return signInAfterSignUp(email, password)
    },
    onSuccess: () => {
      wasLastAttemptUnsure.current = false
    },
    onError: (error) => {
      wasLastAttemptUnsure.current = UNSURE_KINDS.includes(error.kind)
      // The rules the server checked (e.g. Account.EmailTaken) go under their fields.
      applyFieldErrors(form, error)
    },
  })

  const resend = useResendEmailConfirmation()
  const error = mutation.error
  const retrySecondsLeft = useRetryCountdown(error?.kind === 'rateLimited' ? error.retryAt : undefined)

  return {
    form,
    isRegistering: mutation.isPending || mutation.data === 'signedIn',
    retrySecondsLeft,
    // What the fields do not show of a refused sign-up.
    failure: getFormError(form, error),
    // Null while the form is shown.
    outcome: mutation.data === 'signedIn' ? null : (mutation.data ?? null),
    email: mutation.variables?.email ?? '',
    isResending: resend.isPending,
    isConfirmationResent: resend.isSuccess,
    resendFailure: resend.error ?? undefined,
    resendConfirmation: () => {
      if (mutation.variables) {
        resend.mutate({ data: { email: mutation.variables.email } })
      }
    },
    register: form.handleSubmit((values) => {
      Keyboard.dismiss()
      mutation.mutate(values)
    }),
  }
}
