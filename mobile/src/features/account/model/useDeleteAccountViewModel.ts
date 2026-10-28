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
          form.resetField('password')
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
    retrySecondsLeft,
    failure: error?.code === IdentityErrorCode.AccountIncorrectPassword ? undefined : getFormError(form, error),
    deleteAccount: form.handleSubmit((values) => {
      Keyboard.dismiss()
      mutation.mutate({ data: values })
    }),
  }
}
