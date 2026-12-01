// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { toApiError } from '@/shared/api/apiError'

// How the location search reacts to a failed request (the codes of the LocationProblem map 1:1 to the kind):
// - invalid: 400 Search.* – nothing to show for suggestions; a saved place id is dropped from the history.
// - notFound: 404 Search.PlaceNotFound – the place is gone, the history entry is dropped.
// - tooManyRequests: 429 Search.TooManyRequests – the per-IP limit, wait for Retry-After.
// - unavailable: 5xx (Search.RateLimited, Search.ProviderUnavailable, ...), a timeout or no response.
export type LocationSearchErrorKind = 'invalid' | 'notFound' | 'tooManyRequests' | 'unavailable'

export const classifyLocationError = (error: unknown): LocationSearchErrorKind => {
  switch (toApiError(error).kind) {
    case 'validation':
      return 'invalid'
    case 'notFound':
      return 'notFound'
    case 'rateLimited':
      return 'tooManyRequests'
    default:
      return 'unavailable'
  }
}

// Used when a 429 comes without a readable Retry-After.
const DEFAULT_RETRY_AFTER_MS = 5_000

// How long a 429 asks to wait before the next location request.
export const getRetryAfterMs = (error: unknown): number => {
  const { retryAt } = toApiError(error)
  return retryAt === undefined ? DEFAULT_RETRY_AFTER_MS : Math.max(0, retryAt - Date.now())
}
