// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { isAxiosError } from 'axios'

import { type LocationErrorCode } from '@/features/locations/api/generated/models'

import { type GatewayErrorCode } from './generated/errors/gateway/models'
import { IdentityErrorCode } from './generated/errors/identity/models'
import { type FixturesErrorCode } from './generated/models'

// Every stable error code the app can get: from the services it calls and from the gateway in front of them.
export type ApiErrorCode = FixturesErrorCode | LocationErrorCode | IdentityErrorCode | GatewayErrorCode

// The cause of a failure as far as the reaction to it goes; the code tells the exact reason.
export type ApiErrorKind =
  | 'network'
  | 'timeout'
  | 'validation'
  | 'unauthorized'
  | 'forbidden'
  | 'notFound'
  | 'conflict'
  | 'rateLimited'
  | 'unavailable'
  | 'server'
  | 'unknown'

interface ApiErrorDetails {
  status?: number
  code?: ApiErrorCode
  fieldErrors?: Record<string, readonly ApiErrorCode[]>
  retryAt?: number
  // The original error, e.g. the AxiosError.
  cause?: unknown
}

// What every API error is turned into before it reaches the app (see apiInstance). Nothing outside this file reads the
// HTTP status of a failed request, except the session handling in the API client's interceptor. It keeps no request
// body or headers of its own, so logging it never shows a password or a token.
export class ApiError extends Error {
  readonly kind: ApiErrorKind
  // Undefined without a response.
  readonly status?: number
  readonly code?: ApiErrorCode
  // The codes of the broken rules, keyed by the camel-cased path of the field (e.g. `name`, `address.city`); an error
  // that belongs to no field is keyed by its code.
  readonly fieldErrors: Readonly<Record<string, readonly ApiErrorCode[]>>
  // When a 429 lets the next request go (epoch ms), from a readable Retry-After; each caller picks its own default
  // otherwise. Absolute, so an error kept in the cache does not start its wait again when a screen shows it later.
  readonly retryAt?: number

  constructor(kind: ApiErrorKind, { status, code, fieldErrors = {}, retryAt, cause }: ApiErrorDetails = {}) {
    super(code ?? kind, { cause })
    this.name = 'ApiError'
    this.kind = kind
    this.status = status
    this.code = code
    this.fieldErrors = fieldErrors
    this.retryAt = retryAt
  }
}

const kindByStatus = (status: number): ApiErrorKind => {
  switch (status) {
    case 400:
      return 'validation'
    case 401:
      return 'unauthorized'
    case 403:
      return 'forbidden'
    case 404:
      return 'notFound'
    // Request Timeout: like a request that got no answer in time, it may pass on the next attempt.
    case 408:
      return 'timeout'
    case 409:
      return 'conflict'
    case 429:
      return 'rateLimited'
    case 502:
    case 503:
    case 504:
      return 'unavailable'
    default:
      return status >= 500 ? 'server' : 'unknown'
  }
}

// The body of a failed request: the ProblemDetails of the APIs (code, errors) or the OAuth error of /connect/token
// and /connect/revoke (error, error_code). Read defensively: a proxy or a framework error may answer in another shape.
type ErrorBody = Partial<Record<'code' | 'errors' | 'error' | 'error_code', unknown>>

// The codes are not checked against the union: a code the API added later is still a code (see getErrorMessage).
const asCode = (value: unknown): ApiErrorCode | undefined =>
  typeof value === 'string' && value !== '' ? (value as ApiErrorCode) : undefined

const readCode = (body: ErrorBody | undefined): ApiErrorCode | undefined => {
  const code = asCode(body?.code) ?? asCode(body?.error_code)

  // OpenIddict writes some errors on its own (e.g. a revoked or expired refresh token): only `invalid_grant`, no code.
  return code ?? (body?.error === 'invalid_grant' ? IdentityErrorCode.SignInSessionExpired : undefined)
}

// The codes of the field errors. A field without any code (e.g. the default ASP.NET format, messages only) is left out,
// so the error is shown as a whole instead of under a field.
const readFieldErrors = (errors: unknown): Record<string, ApiErrorCode[]> => {
  if (typeof errors !== 'object' || errors === null) {
    return {}
  }

  return Object.fromEntries(
    Object.entries(errors)
      .map(([field, fieldErrors]): [string, ApiErrorCode[]] => [
        field,
        Array.isArray(fieldErrors)
          ? fieldErrors.flatMap((fieldError: unknown) => {
              const code =
                typeof fieldError === 'object' && fieldError !== null && 'code' in fieldError
                  ? asCode(fieldError.code)
                  : undefined
              return code ? [code] : []
            })
          : [],
      ])
      .filter(([, codes]) => codes.length > 0),
  )
}

// Retry-After: a delay in seconds or an HTTP date. A negative delay is unreadable; a date already past means now.
const readRetryAfterSeconds = (header: unknown): number | undefined => {
  if (typeof header !== 'string' || header.trim() === '') {
    return undefined
  }

  const seconds = Number(header)

  if (Number.isFinite(seconds)) {
    return seconds >= 0 ? Math.ceil(seconds) : undefined
  }

  const date = Date.parse(header)
  return Number.isNaN(date) ? undefined : Math.max(0, Math.ceil((date - Date.now()) / 1000))
}

export const toApiError = (error: unknown): ApiError => {
  if (error instanceof ApiError) {
    return error
  }

  if (!isAxiosError(error)) {
    return new ApiError('unknown', { cause: error })
  }

  const { response } = error

  if (!response) {
    const kind = error.code === 'ECONNABORTED' || error.code === 'ETIMEDOUT' ? 'timeout' : 'network'
    return new ApiError(kind, { cause: error })
  }

  const kind = kindByStatus(response.status)
  const retryAfterSeconds = kind === 'rateLimited' ? readRetryAfterSeconds(response.headers['retry-after']) : undefined
  const body = typeof response.data === 'object' && response.data !== null ? (response.data as ErrorBody) : undefined

  return new ApiError(kind, {
    status: response.status,
    code: readCode(body),
    fieldErrors: readFieldErrors(body?.errors),
    retryAt: retryAfterSeconds === undefined ? undefined : Date.now() + retryAfterSeconds * 1000,
    cause: error,
  })
}

// Every code of the error: its own and those of its field errors.
export const getErrorCodes = (error: ApiError): ApiErrorCode[] => {
  const fieldCodes = Object.values(error.fieldErrors).flat()
  return error.code ? [error.code, ...fieldCodes] : fieldCodes
}

// What a screen with no data yet shows instead of its spinner while React Query holds the request back offline.
// One instance, so a screen re-rendered offline keeps getting the same error.
export const OFFLINE_ERROR = new ApiError('network')

// Failures that may pass on their own. Any other answer (a 4xx, also an unexpected one) will not change on retry.
const TRANSIENT_KINDS: readonly ApiErrorKind[] = ['network', 'timeout', 'unavailable', 'server']

const MAX_RETRIES = 2

// React Query retry: only the transient failures.
export const retryTransientFailures = (failureCount: number, error: unknown): boolean =>
  TRANSIENT_KINDS.includes(toApiError(error).kind) && failureCount < MAX_RETRIES

// Meta of a query or mutation whose screen cannot show its error (e.g. the options of a filter), so the global
// handler in queryClient.ts shows it in the snackbar. Every other screen shows its errors itself.
export const SNACKBAR_ERRORS = { errorDisplay: 'snackbar' } as const
