import axios from 'axios'

// How the location search reacts to a failed request (the codes of the LocationProblem map 1:1 to the status):
// - invalid: 400 Search.* – nothing to show for suggestions; a saved place id is dropped from the history.
// - notFound: 404 Search.PlaceNotFound – the place is gone, the history entry is dropped.
// - tooManyRequests: 429 Search.TooManyRequests – the per-IP limit, wait for Retry-After.
// - unavailable: 5xx (Search.RateLimited, Search.ProviderUnavailable, ...), a timeout or no response.
export type LocationSearchErrorKind = 'invalid' | 'notFound' | 'tooManyRequests' | 'unavailable'

export const classifyLocationError = (error: unknown): LocationSearchErrorKind => {
  const status = axios.isAxiosError(error) ? error.response?.status : undefined

  switch (status) {
    case 400:
      return 'invalid'
    case 404:
      return 'notFound'
    case 429:
      return 'tooManyRequests'
    default:
      return 'unavailable'
  }
}

// Used when a 429 comes without a readable Retry-After.
const DEFAULT_RETRY_AFTER_MS = 5_000

// Retry-After of a 429 response: delay in seconds or an HTTP date.
export const getRetryAfterMs = (error: unknown): number => {
  const header: unknown = axios.isAxiosError(error) ? error.response?.headers['retry-after'] : undefined

  if (typeof header !== 'string') {
    return DEFAULT_RETRY_AFTER_MS
  }

  const seconds = Number(header)

  if (Number.isFinite(seconds) && seconds >= 0) {
    return seconds * 1000
  }

  const date = Date.parse(header)
  return Number.isNaN(date) ? DEFAULT_RETRY_AFTER_MS : Math.max(0, date - Date.now())
}
