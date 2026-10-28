import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation } from '@tanstack/react-query'
import { useForm } from 'react-hook-form'
import { Keyboard } from 'react-native'

import { type ApiError, toApiError } from '@/shared/api/apiError'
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

// ViewModel of the sign-up screen: creates the account and signs it in with the same credentials, since the sign-up
// itself issues no tokens.
export const useRegisterViewModel = () => {
  const form = useForm<RegisterFormValues>({
    resolver: zodResolver(registerFormSchema),
    defaultValues: { displayName: '', email: '', password: '', confirmPassword: '' },
    mode: 'onTouched',
  })

  const mutation = useMutation<RegisterOutcome, ApiError, RegisterFormValues>({
    mutationFn: async ({ displayName, email, password }) => {
      await registerUser({ displayName, email, password })

      try {
        await signIn(email, password)
        return 'signedIn'
      } catch (error) {
        return toApiError(error).code === IdentityErrorCode.SignInEmailNotConfirmed ? 'confirmEmail' : 'created'
      }
    },
    // The rules the server checked (e.g. Account.EmailTaken) go under their fields.
    onError: (error) => applyFieldErrors(form, error),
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
