import axios from 'axios'

// The request never reached the server – no connection (a timeout has its own code, ECONNABORTED).
export const isNetworkError = (error: unknown): boolean =>
  axios.isAxiosError(error) && !error.response && error.code === axios.AxiosError.ERR_NETWORK

// The server answered 404 – the requested record does not exist (or is no longer public).
export const isNotFoundError = (error: unknown): boolean => axios.isAxiosError(error) && error.response?.status === 404

// A timeout and rate limiting may pass on the next attempt; any other 4xx will not.
const RETRYABLE_CLIENT_STATUSES = new Set([408, 429])

const isFinalClientError = (error: unknown): boolean => {
  const status = axios.isAxiosError(error) ? error.response?.status : undefined
  return status !== undefined && status >= 400 && status < 500 && !RETRYABLE_CLIENT_STATUSES.has(status)
}

// Same retries as the query client default (2) for network and server errors; a client error is final.
export const retryUnlessClientError = (failureCount: number, error: unknown): boolean =>
  !isFinalClientError(error) && failureCount < 2
