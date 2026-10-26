import { type TFunction } from 'i18next'

import { type ApiError, type ApiErrorCode } from '@/shared/api/apiError'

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

// The message of a failed request: by its code, or by its kind when the code is missing or unknown to this version of
// the panel (e.g. a code the API added later).
export const getErrorMessage = (t: TFunction, error: ApiError): string => {
  const fallback = t(`errors.kinds.${error.kind}`)
  return error.code ? t(getErrorCodeKey(error.code), { defaultValue: fallback }) : fallback
}
