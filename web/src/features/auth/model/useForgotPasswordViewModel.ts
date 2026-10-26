import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'

import { useRequestPasswordReset } from '../api/generated/authApi'
import { getAccountRequestFailure } from '../api/identityProblem'
import { type EmailFormValues, emailFormSchema } from './authForms'

// ViewModel of the "forgot password" page. The API answers the same whether the account exists or not, and so does
// the page.
export const useForgotPasswordViewModel = () => {
  const form = useForm<EmailFormValues>({
    resolver: zodResolver(emailFormSchema),
    defaultValues: { email: '' },
  })

  const mutation = useRequestPasswordReset()

  return {
    form,
    isSending: mutation.isPending,
    isSent: mutation.isSuccess,
    failure: mutation.error ? getAccountRequestFailure(mutation.error) : undefined,
    send: form.handleSubmit((data) => mutation.mutate({ data })),
  }
}
