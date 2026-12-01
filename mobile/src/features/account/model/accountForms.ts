// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { z } from 'zod'

import { currentPasswordField, displayNameField } from '@/features/auth/model/authForms'

// The fields are named like the requests (UpdateUserProfileRequest, DeleteAccountRequest), so the server's field errors
// find them.
export const displayNameFormSchema = z.object({
  displayName: displayNameField,
})

export type DisplayNameFormValues = z.infer<typeof displayNameFormSchema>

export const deleteAccountFormSchema = z.object({
  password: currentPasswordField,
})

export type DeleteAccountFormValues = z.infer<typeof deleteAccountFormSchema>
