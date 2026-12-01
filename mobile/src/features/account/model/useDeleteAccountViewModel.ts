// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Keyboard } from 'react-native'

import { useDeleteAccount } from '@/features/auth/api/generated/authApi'
import { endSession } from '@/features/auth/session/authSession'
import { applyFieldErrors, getFormError } from '@/shared/api/formErrors'
import { IdentityErrorCode } from '@/shared/api/generated/errors/identity/models'
import { notify } from '@/shared/feedback/feedbackStore'
import { useRetryCountdown } from '@/shared/hooks/useRetryCountdown'
import { getErrorCodeKey } from '@/shared/i18n/errorMessage'

import { type DeleteAccountFormValues, deleteAccountFormSchema } from './accountForms'

// ViewModel of the account deletion, confirmed with the current password. Once deleted, the session ends here: the
// screen is signed-in only (see the root layout), so it closes on its own over the guest profile.
export const useDeleteAccountViewModel = () => {
  const form = useForm<DeleteAccountFormValues>({
    resolver: zodResolver(deleteAccountFormSchema),
    defaultValues: { password: '' },
    mode: 'onTouched',
  })

  const mutation = useDeleteAccount({
    mutation: {
      onSuccess: () => {
        endSession(null)
        notify.info('account.deleteAccount.done')
      },
      onError: (error) => {
        applyFieldErrors(form, error)

        // A wrong password goes under the field, typed again from scratch. A lockout (SignIn.LockedOut), the last
        // administrator or a rate limit stay above the button.
        if (error.code === IdentityErrorCode.AccountIncorrectPassword) {
          // Kept touched, so the field is validated again as the password is typed and the error goes away.
          form.resetField('password', { keepTouched: true })
          form.setError('password', { type: 'server', message: getErrorCodeKey(error.code) }, { shouldFocus: true })
        }
      },
    },
  })

  const error = mutation.error
  const retrySecondsLeft = useRetryCountdown(error?.kind === 'rateLimited' ? error.retryAt : undefined)

  return {
    form,
    // Stays busy after success until the screen has closed.
    isDeleting: mutation.isPending || mutation.isSuccess,
    // The answer is awaited: leaving the screen now would look like cancelling a deletion that still happens. Not
    // after success, when the screen closes on its own.
    isRequestPending: mutation.isPending,
    retrySecondsLeft,
    failure: error?.code === IdentityErrorCode.AccountIncorrectPassword ? undefined : getFormError(form, error),
    // Once: the keyboard's "go" stays live while the deletion runs and until the screen has closed.
    deleteAccount: form.handleSubmit((values) => {
      if (mutation.isPending || mutation.isSuccess) {
        return
      }

      Keyboard.dismiss()
      mutation.mutate({ data: values })
    }),
  }
}
