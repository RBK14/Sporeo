// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ParseKeys } from 'i18next'
import { z } from 'zod'

// Keys of auth.form.errors; the messages are the full i18n keys (see fieldErrorText).
export type AuthFormErrorKey = 'emailRequired' | 'emailInvalid' | 'passwordRequired' | 'passwordRules' | 'passwordsDoNotMatch'

const formError = (key: AuthFormErrorKey) => ({ message: `auth.form.errors.${key}` satisfies ParseKeys })

// Mirrors the Identity password rules (Identity:Accounts:Password); the API stays the source of truth.
const PASSWORD_MIN_LENGTH = 8

const emailField = z.string().trim().min(1, formError('emailRequired')).email(formError('emailInvalid'))

export const signInFormSchema = z.object({
  email: emailField,
  // Not trimmed: spaces may be part of a password.
  password: z.string().min(1, formError('passwordRequired')),
})

export type SignInFormValues = z.infer<typeof signInFormSchema>

// Asking for a password reset or a new confirmation link.
export const emailFormSchema = z.object({
  email: emailField,
})

export type EmailFormValues = z.infer<typeof emailFormSchema>

export const resetPasswordFormSchema = z
  .object({
    newPassword: z
      .string()
      .min(PASSWORD_MIN_LENGTH, formError('passwordRules'))
      .regex(/\d/, formError('passwordRules'))
      .regex(/\p{Ll}/u, formError('passwordRules'))
      .regex(/\p{Lu}/u, formError('passwordRules')),
    confirmPassword: z.string(),
  })
  .refine(({ newPassword, confirmPassword }) => newPassword === confirmPassword, {
    ...formError('passwordsDoNotMatch'),
    path: ['confirmPassword'],
  })

export type ResetPasswordFormValues = z.infer<typeof resetPasswordFormSchema>
