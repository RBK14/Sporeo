import { type AxiosError, isAxiosError } from 'axios'

import {
  type IdentityErrorCode,
  type IdentityProblem,
  type IdentityValidationProblem,
} from '@/shared/api/generated/errors/identity/models'

// Used when a 429 comes without a readable Retry-After.
const DEFAULT_RETRY_AFTER_SECONDS = 60

// Retry-After of the rate limits, in seconds (the gateway exposes the header to scripts).
export const getRetryAfterSeconds = (error: AxiosError): number => {
  const seconds = Number(error.response?.headers['retry-after'])
  return Number.isFinite(seconds) && seconds > 0 ? Math.ceil(seconds) : DEFAULT_RETRY_AFTER_SECONDS
}

// Every code of an Identity problem: its own and those of its field errors.
export const getIdentityErrorCodes = (error: unknown): IdentityErrorCode[] => {
  if (!isAxiosError<Partial<IdentityProblem & IdentityValidationProblem>>(error) || !error.response?.data) {
    return []
  }

  const { code, errors } = error.response.data
  const fieldCodes = Object.values(errors ?? {}).flatMap((fieldErrors) => fieldErrors.map((fieldError) => fieldError.code))

  return code ? [code, ...fieldCodes] : fieldCodes
}

// How a failed account request (reset, confirmation, ...) is presented to the user.
export type AccountRequestFailure = 'validation' | 'rateLimited' | 'network' | 'unknown'

export const getAccountRequestFailure = (error: unknown): AccountRequestFailure => {
  if (!isAxiosError(error)) {
    return 'unknown'
  }

  switch (error.response?.status) {
    case undefined:
      return 'network'
    case 400:
      return 'validation'
    case 429:
      return 'rateLimited'
    default:
      return 'unknown'
  }
}
