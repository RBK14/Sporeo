// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ParseKeys } from 'i18next'
import { z } from 'zod'

// Mirrors the API validation (FieldLengths.SportName).
export const SPORT_NAME_MAX_LENGTH = 100

// Keys of sports.form.errors; the messages are the full i18n keys (see fieldErrorText).
export type SportFormErrorKey = 'nameRequired' | 'nameTooLong'

const formError = (key: SportFormErrorKey) => ({ message: `sports.form.errors.${key}` satisfies ParseKeys })

// Shared by the create and rename forms – a sport has only its name to edit.
export const sportFormSchema = z.object({
  name: z.string().trim().min(1, formError('nameRequired')).max(SPORT_NAME_MAX_LENGTH, formError('nameTooLong')),
})

export type SportFormValues = z.infer<typeof sportFormSchema>
