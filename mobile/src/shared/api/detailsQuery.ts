import { type UseQueryResult } from '@tanstack/react-query'

import { isNotFoundError, retryUnlessClientError } from './errors'

// Query options shared by the details screens (a fixture, a venue, ...).
export const DETAILS_QUERY_OPTIONS = { retry: retryUnlessClientError }

export interface DetailsState<TData> {
  data: TData | undefined
  isPending: boolean
  // The record does not exist (or is no longer public) – a final answer, not worth a retry button.
  isNotFound: boolean
  // Nothing could be loaded; a failed refresh keeps the loaded data on screen instead.
  isLoadError: boolean
  isRefetching: boolean
  refetch: () => void
}

// What a details screen needs to know about its query.
export const toDetailsState = <TData>(query: UseQueryResult<TData, unknown>): DetailsState<TData> => ({
  data: query.data,
  isPending: query.isPending,
  isNotFound: !query.data && isNotFoundError(query.error),
  isLoadError: query.isError && !query.data,
  isRefetching: query.isRefetching,
  refetch: () => void query.refetch(),
})
