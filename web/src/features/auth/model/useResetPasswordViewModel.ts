import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'

import { IdentityErrorCode } from '@/shared/api/generated/errors/identity/models'

import { useResetPassword } from '../api/generated/authApi'
import { getAccountRequestFailure, getIdentityErrorCodes } from '../api/identityProblem'
import { type ResetPasswordFormValues, resetPasswordFormSchema } from './authForms'
import { type EmailLinkSearch, useEmailLink } from './emailLink'

// Codes that mean the link itself is unusable, not the new password.
const INVALID_LINK_CODES: readonly IdentityErrorCode[] = [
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
      // A password the API rejects although it passed the rules mirrored here (e.g. the rules have changed).
      onError: (error) => {
        if (getIdentityErrorCodes(error).includes(IdentityErrorCode.AccountInvalidPassword)) {
          form.setError('newPassword', { message: 'passwordRules' })
        }
      },
    },
  })

  const codes = getIdentityErrorCodes(mutation.error)
  const isInvalidLink = !link || codes.some((code) => INVALID_LINK_CODES.includes(code))
  const isPasswordRejected = codes.includes(IdentityErrorCode.AccountInvalidPassword)

  const step: ResetPasswordStep = isInvalidLink ? 'invalidLink' : mutation.isSuccess ? 'done' : 'form'

  return {
    form,
    step,
    isSaving: mutation.isPending,
    failure: mutation.error && !isPasswordRejected ? getAccountRequestFailure(mutation.error) : undefined,
    save: form.handleSubmit(({ newPassword }) => {
      if (link) {
        mutation.mutate({ data: { ...link, newPassword } })
      }
    }),
  }
}
