// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ParseKeys } from 'i18next'
import { z } from 'zod'

// Keys of auth.form.errors; the messages are the full i18n keys (see fieldErrorText).
export type AuthFormErrorKey =
  'emailRequired' | 'emailInvalid' | 'passwordRequired' | 'passwordRules' | 'passwordsDoNotMatch' | 'displayNameLength'

const formError = (key: AuthFormErrorKey) => ({ message: `auth.form.errors.${key}` satisfies ParseKeys })

// Mirror the Identity rules (Identity:Accounts:Password, the profile display name); the API stays the source of truth.
const PASSWORD_MIN_LENGTH = 8
const DISPLAY_NAME_MIN_LENGTH = 2
const DISPLAY_NAME_MAX_LENGTH = 50

const emailField = z.string().trim().min(1, formError('emailRequired')).email(formError('emailInvalid'))

// Not trimmed: spaces may be part of a password.
export const currentPasswordField = z.string().min(1, formError('passwordRequired'))

export const displayNameField = z
  .string()
  .trim()
  .min(DISPLAY_NAME_MIN_LENGTH, formError('displayNameLength'))
  .max(DISPLAY_NAME_MAX_LENGTH, formError('displayNameLength'))

const newPasswordField = z
  .string()
  .min(PASSWORD_MIN_LENGTH, formError('passwordRules'))
  .regex(/\d/, formError('passwordRules'))
  .regex(/\p{Ll}/u, formError('passwordRules'))
  .regex(/\p{Lu}/u, formError('passwordRules'))

export const signInFormSchema = z.object({
  email: emailField,
  password: currentPasswordField,
})

export type SignInFormValues = z.infer<typeof signInFormSchema>

// The fields are named like the request (RegisterUserRequest), so the server's field errors find them.
export const registerFormSchema = z
  .object({
    displayName: displayNameField,
    email: emailField,
    password: newPasswordField,
    confirmPassword: z.string(),
  })
  .refine(({ password, confirmPassword }) => password === confirmPassword, {
    ...formError('passwordsDoNotMatch'),
    path: ['confirmPassword'],
  })

export type RegisterFormValues = z.infer<typeof registerFormSchema>

// Asking for a password reset.
export const emailFormSchema = z.object({
  email: emailField,
})

export type EmailFormValues = z.infer<typeof emailFormSchema>
