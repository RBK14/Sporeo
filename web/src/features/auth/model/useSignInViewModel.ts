import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation } from '@tanstack/react-query'

import { useResendEmailConfirmation } from '../api/generated/authApi'
import { getAccountRequestFailure } from '../api/identityProblem'
import { type OAuthFailure, parseOAuthError } from '../api/oauthClient'
import { SessionEndedError, signIn } from '../session/authSession'
import { useAuthStore } from '../stores/authStore'
import { type SignInFormValues, signInFormSchema } from './authForms'
import { useRetryCountdown } from './useRetryCountdown'

// Keys of auth.signIn.failures.
export type SignInFailure = OAuthFailure['kind'] | 'forbidden'

const toSignInFailure = (error: unknown): SignInFailure =>
  error instanceof SessionEndedError ? 'forbidden' : parseOAuthError(error).kind

// ViewModel of the sign-in page. After a successful sign-in the route guard of /login opens the requested page.
export const useSignInViewModel = () => {
  const endReason = useAuthStore((state) => state.endReason)
  const retry = useRetryCountdown()

  const form = useForm<SignInFormValues>({
    resolver: zodResolver(signInFormSchema),
    defaultValues: { email: '', password: '' },
  })

  const mutation = useMutation<void, unknown, SignInFormValues>({
    mutationFn: ({ email, password }) => signIn(email, password),
    onError: (error) => {
      const failure = parseOAuthError(error)

      if (failure.kind === 'rateLimited') {
        retry.start(failure.retryAfterSeconds)
      }

      form.resetField('password')
    },
  })

  const resend = useResendEmailConfirmation()
  const failure = mutation.error ? toSignInFailure(mutation.error) : undefined

  return {
    form,
    // Stays busy after success until the guard has navigated away.
    isSigningIn: mutation.isPending || mutation.isSuccess,
    retrySecondsLeft: retry.secondsLeft,
    failure,
    // Why the previous session ended – shown until the next attempt.
    endReason: mutation.isIdle ? endReason : null,
    canResendConfirmation: failure === 'emailNotConfirmed' && !resend.isSuccess,
    isResending: resend.isPending,
    isConfirmationResent: resend.isSuccess,
    resendFailure: resend.error ? getAccountRequestFailure(resend.error) : undefined,
    // The address of the refused sign-in, as validated and trimmed by the form – not the field, which may have changed.
    resendConfirmation: () => {
      if (mutation.variables) {
        resend.mutate({ data: { email: mutation.variables.email } })
      }
    },
    signIn: form.handleSubmit((values) => {
      resend.reset()
      mutation.mutate(values)
    }),
  }
}
