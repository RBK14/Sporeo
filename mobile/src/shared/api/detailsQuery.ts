import { type UseQueryResult } from '@tanstack/react-query'

import { type ApiError, isMissingRecord } from './apiError'
import { refetchWithFeedback } from './refetchWithFeedback'

export interface DetailsState<TData> {
  data: TData | undefined
  isPending: boolean
  // The record does not exist (or is no longer public) – a final answer, not worth a retry button.
  isNotFound: boolean
  // Nothing could be loaded; a failed refresh keeps the loaded data on screen instead.
  loadError: ApiError | null
  // The retry of a load error is in flight.
  isRetrying: boolean
  isRefetching: boolean
  // Pull-to-refresh: a failure with the data on screen goes to the snackbar.
  refresh: () => void
  retry: () => void
}

// What a details screen needs to know about its query. The default retry of the query client already gives up on
// a missing record (see retryTransientFailures).
export const toDetailsState = <TData>(query: UseQueryResult<TData, ApiError>): DetailsState<TData> => {
  const loadError = !query.data && query.error ? query.error : null

  return {
    data: query.data,
    isPending: query.isPending,
    isNotFound: loadError !== null && isMissingRecord(loadError),
    loadError,
    isRetrying: loadError !== null && query.isFetching,
    isRefetching: query.isRefetching && !loadError,
    refresh: () => void refetchWithFeedback(query.refetch),
    retry: () => void query.refetch(),
  }
}
