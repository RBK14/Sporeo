import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'

import { type ApiErrorCode, getErrorCodes, INLINE_ERRORS } from '@/shared/api/apiError'
import { getFormError, showFieldErrors } from '@/shared/api/formErrors'
import { IdentityErrorCode } from '@/shared/api/generated/errors/identity/models'
import { getErrorCodeKey } from '@/shared/i18n/errorMessage'

import { useResetPassword } from '../api/generated/authApi'
import { type ResetPasswordFormValues, resetPasswordFormSchema } from './authForms'
import { type EmailLinkSearch, useEmailLink } from './emailLink'

// Codes that mean the link itself is unusable, not the new password.
const INVALID_LINK_CODES: readonly ApiErrorCode[] = [
  IdentityErrorCode.AccountInvalidResetToken,
  IdentityErrorCode.AccountUserIdRequired,
  IdentityErrorCode.AccountTokenRequired,
]

export type ResetPasswordStep = 'form' | 'invalidLink' | 'done'

// ViewModel of the page the password reset e-mail links to. Works for every account, not only administrators.
export const useResetPasswordViewModel = (search: EmailLinkSearch, clearSearch: () => void) => {
  const link = useEmailLink(search, clearSearch)

  const form = useForm<ResetPasswordFormValues>({
    resolver: zodResolver(resetPasswordFormSchema),
    defaultValues: { newPassword: '', confirmPassword: '' },
  })

  const mutation = useResetPassword({
    mutation: {
      meta: INLINE_ERRORS,
      // A password the API rejects although it passed the rules mirrored here (e.g. the rules have changed). As a field
      // error it is shown under its field by applyFieldErrors.
      onError: (error) => {
        if (error.code === IdentityErrorCode.AccountInvalidPassword) {
          form.setError('newPassword', { type: 'server', message: getErrorCodeKey(error.code) })
        }
      },
    },
  })

  const codes = mutation.error ? getErrorCodes(mutation.error) : []
  const isInvalidLink = !link || codes.some((code) => INVALID_LINK_CODES.includes(code))
  const isPasswordRejected = mutation.error?.code === IdentityErrorCode.AccountInvalidPassword

  const step: ResetPasswordStep = isInvalidLink ? 'invalidLink' : mutation.isSuccess ? 'done' : 'form'

  return {
    form,
    step,
    isSaving: mutation.isPending,
    // A rejected password is shown under its field.
    failure: isPasswordRejected ? undefined : getFormError(form, mutation.error),
    save: form.handleSubmit(({ newPassword }) => {
      if (link) {
        mutation.mutate({ data: { ...link, newPassword } }, showFieldErrors(form))
      }
    }),
  }
}
