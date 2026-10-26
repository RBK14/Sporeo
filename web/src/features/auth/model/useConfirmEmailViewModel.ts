import { useEffect, useRef } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'

import { useConfirmEmail, useResendEmailConfirmation } from '../api/generated/authApi'
import { getAccountRequestFailure, getRetryAfterSeconds } from '../api/identityProblem'
import { type EmailFormValues, emailFormSchema } from './authForms'
import { type EmailLinkSearch, useEmailLink } from './emailLink'
import { useRetryCountdown } from './useRetryCountdown'

export type ConfirmEmailStep = 'pending' | 'confirmed' | 'invalidLink' | 'failed'

// ViewModel of the page the confirmation e-mail links to: confirms on opening, and offers a new link when this one is
// invalid or expired. Works for every account, not only administrators.
export const useConfirmEmailViewModel = (search: EmailLinkSearch, clearSearch: () => void) => {
  const link = useEmailLink(search, clearSearch)
  const retryCountdown = useRetryCountdown()

  const confirmation = useConfirmEmail({
    mutation: {
      onError: (error) => {
        if (getAccountRequestFailure(error) === 'rateLimited') {
          retryCountdown.start(getRetryAfterSeconds(error))
        }
      },
    },
  })
  const { mutate: confirm } = confirmation

  // Confirmed once even though StrictMode runs the effect twice.
  const isStarted = useRef(false)

  useEffect(() => {
    if (link && !isStarted.current) {
      isStarted.current = true
      confirm({ data: link })
    }
  }, [link, confirm])

  const confirmationFailure = confirmation.error ? getAccountRequestFailure(confirmation.error) : undefined

  // A 400 means an invalid or expired link (Account.InvalidConfirmationToken) or a broken one.
  const step: ConfirmEmailStep =
    !link || confirmationFailure === 'validation'
      ? 'invalidLink'
      : confirmation.isSuccess
        ? 'confirmed'
        : confirmationFailure
          ? 'failed'
          : 'pending'

  const resendForm = useForm<EmailFormValues>({
    resolver: zodResolver(emailFormSchema),
    defaultValues: { email: '' },
  })

  const resend = useResendEmailConfirmation()

  return {
    step,
    confirmationFailure,
    retrySecondsLeft: retryCountdown.secondsLeft,
    // The link has already left the address bar – a transient failure is retried with the copy kept here.
    retry: () => {
      if (link) {
        confirm({ data: link })
      }
    },
    resendForm,
    isResending: resend.isPending,
    isResent: resend.isSuccess,
    resendFailure: resend.error ? getAccountRequestFailure(resend.error) : undefined,
    resend: resendForm.handleSubmit((data) => resend.mutate({ data })),
  }
}
