import { type AxiosError } from 'axios'

// How a failed admin API call is presented to the user.
export type ProblemKind = 'validation' | 'notFound' | 'conflict' | 'unavailable' | 'unknown'

export const getProblemKind = (error: AxiosError): ProblemKind => {
  switch (error.response?.status) {
    case 400:
      return 'validation'
    case 404:
      return 'notFound'
    case 409:
      return 'conflict'
    case 503:
      return 'unavailable'
    default:
      return 'unknown'
  }
}

// A malformed id is rejected with 400 – for the user it is the same as a missing record.
export const isMissingRecord = (error: AxiosError): boolean => {
  const kind = getProblemKind(error)
  return kind === 'notFound' || kind === 'validation'
}

// React Query retry of a record loaded by its id: a missing record will not appear on retry, so its error is shown
// right away.
export const retryUnlessMissing = (failureCount: number, error: AxiosError): boolean =>
  !isMissingRecord(error) && failureCount < 3
