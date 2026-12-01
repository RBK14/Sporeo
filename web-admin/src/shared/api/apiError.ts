// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { isAxiosError } from 'axios'

import { type FixturesErrorCode } from './generated/models'
import { type GatewayErrorCode } from './generated/errors/gateway/models'
import { IdentityErrorCode } from './generated/errors/identity/models'

// Every stable error code the panel can get: from the services it calls and from the gateway in front of them.
export type ApiErrorCode = FixturesErrorCode | IdentityErrorCode | GatewayErrorCode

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

// Used when a 429 comes without a readable Retry-After.
const DEFAULT_RETRY_AFTER_SECONDS = 60

interface ApiErrorDetails {
  status?: number
  code?: ApiErrorCode
  fieldErrors?: Record<string, readonly ApiErrorCode[]>
  retryAfterSeconds?: number
  // The original error, e.g. the AxiosError.
  cause?: unknown
}

// What every API error is turned into before it reaches the app (see apiInstance and the OAuth client). Nothing outside
// this file reads the HTTP status of a failed request, except the session handling in the API client's interceptor.
export class ApiError extends Error {
  readonly kind: ApiErrorKind
  // Undefined without a response.
  readonly status?: number
  readonly code?: ApiErrorCode
  // The codes of the broken rules, keyed by the camel-cased path of the field (e.g. `name`, `address.city`); an error
  // that belongs to no field is keyed by its code.
  readonly fieldErrors: Readonly<Record<string, readonly ApiErrorCode[]>>
  // Set for a 429: Retry-After (the gateway exposes the header to scripts).
  readonly retryAfterSeconds?: number

  constructor(
    kind: ApiErrorKind,
    { status, code, fieldErrors = {}, retryAfterSeconds, cause }: ApiErrorDetails = {},
  ) {
    super(code ?? kind, { cause })
    this.name = 'ApiError'
    this.kind = kind
    this.status = status
    this.code = code
    this.fieldErrors = fieldErrors
    this.retryAfterSeconds = retryAfterSeconds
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

const readRetryAfterSeconds = (header: unknown): number => {
  const seconds = Number(header)
  return Number.isFinite(seconds) && seconds > 0 ? Math.ceil(seconds) : DEFAULT_RETRY_AFTER_SECONDS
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
  const body = typeof response.data === 'object' && response.data !== null ? (response.data as ErrorBody) : undefined

  return new ApiError(kind, {
    status: response.status,
    code: readCode(body),
    fieldErrors: readFieldErrors(body?.errors),
    retryAfterSeconds: kind === 'rateLimited' ? readRetryAfterSeconds(response.headers['retry-after']) : undefined,
    cause: error,
  })
}

// Every code of the error: its own and those of its field errors.
export const getErrorCodes = (error: ApiError): ApiErrorCode[] => {
  const fieldCodes = Object.values(error.fieldErrors).flat()
  return error.code ? [error.code, ...fieldCodes] : fieldCodes
}

// A malformed id is rejected with 400 – for the user it is the same as a missing record.
export const isMissingRecord = (error: ApiError): boolean => error.kind === 'notFound' || error.kind === 'validation'

// Failures that may pass on their own. Any other answer (a 4xx, also an unexpected one) will not change on retry.
const TRANSIENT_KINDS: readonly ApiErrorKind[] = ['network', 'timeout', 'unavailable', 'server']

const MAX_RETRIES = 3

// React Query retry: only the transient failures.
export const retryTransientFailures = (failureCount: number, error: unknown): boolean =>
  TRANSIENT_KINDS.includes(toApiError(error).kind) && failureCount < MAX_RETRIES

// Meta of a query whose screen cannot show its error (e.g. the options of a filter), so the global handler in
// app/queryClient.ts shows it in the snackbar of the panel. Every other screen shows its errors itself.
export const SNACKBAR_ERRORS = { errorDisplay: 'snackbar' } as const
