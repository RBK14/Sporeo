// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type FieldPath, type FieldValues, type UseFormReturn } from 'react-hook-form'

import { getErrorCodeKey, hasErrorMessage } from '@/shared/i18n/errorMessage'

import { ApiError, type ApiErrorCode } from './apiError'

// Request fields named differently in the form, e.g. { venueId: 'venue' }.
export type FieldRenames<TValues extends FieldValues> = Partial<Record<string, FieldPath<TValues>>>

// The field of the form an API field error belongs to. The forms mirror their requests, which are flat.
const findField = <TValues extends FieldValues>(
  form: UseFormReturn<TValues>,
  key: string,
  renames: FieldRenames<TValues>,
): FieldPath<TValues> | undefined =>
  renames[key] ?? (key in form.getValues() ? (key as FieldPath<TValues>) : undefined)

// The field showing a field error: its first code with a message goes under it. A code without a message (unknown to
// this version of the panel) is left to the message above the form, which falls back to the kind.
const findShownError = <TValues extends FieldValues>(
  form: UseFormReturn<TValues>,
  key: string,
  codes: readonly ApiErrorCode[],
  renames: FieldRenames<TValues>,
) => {
  const field = findField(form, key, renames)
  const code = codes.find(hasErrorMessage)

  return field && code ? { field, code } : undefined
}

// Shows the broken rules of a rejected request under the fields they belong to, like the rules checked by zod. The
// message is the i18n key of the code (see fieldErrorText).
export const applyFieldErrors = <TValues extends FieldValues>(
  form: UseFormReturn<TValues>,
  error: ApiError,
  renames: FieldRenames<TValues> = {},
) => {
  for (const [key, codes] of Object.entries(error.fieldErrors)) {
    const shown = findShownError(form, key, codes, renames)

    if (shown) {
      form.setError(shown.field, { type: 'server', message: getErrorCodeKey(shown.code) })
    }
  }
}

// What the message above the form shows of a rejected request: nothing when its fields show all of it (see
// applyFieldErrors), the first rule no field shows, or the error itself when it is not about the fields.
export const getFormError = <TValues extends FieldValues>(
  form: UseFormReturn<TValues>,
  error: ApiError | null,
  renames: FieldRenames<TValues> = {},
): ApiError | undefined => {
  const entries = Object.entries(error?.fieldErrors ?? {})

  if (!error || entries.length === 0) {
    return error ?? undefined
  }

  const [code] = entries
    .filter(([key, codes]) => !findShownError(form, key, codes, renames))
    .flatMap(([, codes]) => codes)

  return code ? new ApiError(error.kind, { status: error.status, code, cause: error }) : undefined
}

// The mutate options of a form's save, so its field errors go under the fields.
export const showFieldErrors = <TValues extends FieldValues>(
  form: UseFormReturn<TValues>,
  renames: FieldRenames<TValues> = {},
) => ({ onError: (error: ApiError) => applyFieldErrors(form, error, renames) })
