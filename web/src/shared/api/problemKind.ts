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
