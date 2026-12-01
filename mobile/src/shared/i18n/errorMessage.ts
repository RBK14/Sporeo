// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import i18n, { type TFunction } from 'i18next'

import { type ApiError, type ApiErrorCode, type ApiErrorKind } from '@/shared/api/apiError'

// 'Venue.Address.EmptyCity' → { Venue: { Address: { EmptyCity: string } } }
type NestedMessage<TCode extends string> = TCode extends `${infer Head}.${infer Rest}`
  ? { [K in Head]: NestedMessage<Rest> }
  : { [K in TCode]: string }

type UnionToIntersection<TUnion> = (TUnion extends unknown ? (value: TUnion) => void : never) extends (
  value: infer TIntersection,
) => void
  ? TIntersection
  : never

// The shape of errors.codes in locales/en/errors.ts: a message for every code of the union, nested like the code.
// A code the API adds to its contract does not compile until it has a message.
export type ErrorCodeMessages = UnionToIntersection<NestedMessage<ApiErrorCode>>

// The i18n key of a code (Venue.Address.EmptyCity is errors.codes.Venue.Address.EmptyCity).
export const getErrorCodeKey = (code: ApiErrorCode) => `errors.codes.${code}` as const

// False for a code this version of the app does not know yet (e.g. one the API added later).
export const hasErrorMessage = (code: ApiErrorCode): boolean => i18n.exists(getErrorCodeKey(code))

// The message of a failed request: by its code, or by its kind when the code is missing or unknown. A screen may say
// more than the kind does in its context (kindMessages, already translated).
export const getErrorMessage = (
  t: TFunction,
  error: ApiError,
  kindMessages: Partial<Record<ApiErrorKind, string>> = {},
): string =>
  error.code && hasErrorMessage(error.code)
    ? t(getErrorCodeKey(error.code))
    : (kindMessages[error.kind] ?? t(`errors.kinds.${error.kind}`))

// The groups of ErrorState: kinds that ask the user for the same thing share a title and a message.
export type ErrorStateGroup = 'network' | 'timeout' | 'unavailable' | 'rateLimited' | 'unknown'

export const errorStateGroupOf = (kind: ApiErrorKind): ErrorStateGroup => {
  switch (kind) {
    case 'network':
    case 'timeout':
    case 'rateLimited':
      return kind
    case 'unavailable':
    case 'server':
      return 'unavailable'
    default:
      return 'unknown'
  }
}
