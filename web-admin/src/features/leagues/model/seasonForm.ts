// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ParseKeys } from 'i18next'
import { z } from 'zod'

// Mirrors the API validation (FieldLengths.SeasonName).
export const SEASON_NAME_MAX_LENGTH = 100

// Keys of leagues.seasons.form.errors; the messages are the full i18n keys (see fieldErrorText).
export type SeasonFormErrorKey = 'nameRequired' | 'nameTooLong'

const formError = (key: SeasonFormErrorKey) => ({ message: `leagues.seasons.form.errors.${key}` satisfies ParseKeys })

export const seasonFormSchema = z.object({
  name: z.string().trim().min(1, formError('nameRequired')).max(SEASON_NAME_MAX_LENGTH, formError('nameTooLong')),
})

export type SeasonFormValues = z.infer<typeof seasonFormSchema>
