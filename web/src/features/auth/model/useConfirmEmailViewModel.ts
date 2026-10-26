import { useEffect, useRef } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'

import { INLINE_ERRORS } from '@/shared/api/apiError'
import { getFormError, showFieldErrors } from '@/shared/api/formErrors'

import { useConfirmEmail, useResendEmailConfirmation } from '../api/generated/authApi'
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
      meta: INLINE_ERRORS,
      onError: ({ retryAfterSeconds }) => {
        if (retryAfterSeconds) {
          retryCountdown.start(retryAfterSeconds)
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

  const confirmationFailure = confirmation.error ?? undefined

  // A 400 means an invalid or expired link (Account.InvalidConfirmationToken) or a broken one.
  const step: ConfirmEmailStep =
    !link || confirmationFailure?.kind === 'validation'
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

  const resend = useResendEmailConfirmation({ mutation: { meta: INLINE_ERRORS } })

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
    resendFailure: getFormError(resendForm, resend.error),
    resend: resendForm.handleSubmit((data) =>
      resend.mutate({ data }, showFieldErrors(resendForm)),
    ),
  }
}
