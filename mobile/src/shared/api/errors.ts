import axios from 'axios'

// The request never reached the server – no connection (a timeout has its own code, ECONNABORTED).
export const isNetworkError = (error: unknown): boolean =>
  axios.isAxiosError(error) && !error.response && error.code === axios.AxiosError.ERR_NETWORK

// The server answered 404 – the requested record does not exist (or is no longer public).
export const isNotFoundError = (error: unknown): boolean => axios.isAxiosError(error) && error.response?.status === 404

// Same retries as the query client default (2), but a missing record is final – no point asking again.
export const retryUnlessNotFound = (failureCount: number, error: unknown): boolean =>
  !isNotFoundError(error) && failureCount < 2
