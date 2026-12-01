// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type UseQueryResult } from '@tanstack/react-query'

import { type ApiError } from './apiError'
import { loadErrorOf } from './loadError'
import { refetchWithFeedback } from './refetchWithFeedback'

export interface DetailsState<TData> {
  data: TData | undefined
  isPending: boolean
  // The record does not exist (or is no longer public) – a final answer, not worth a retry button. A malformed id
  // never reaches the API: the routes take only a GUID, so it is a 404 too.
  isNotFound: boolean
  // Nothing could be loaded, also while offline; a failed refresh keeps the loaded data on screen instead.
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
  const loadError = loadErrorOf(query)

  return {
    data: query.data,
    isPending: query.isPending,
    isNotFound: loadError?.kind === 'notFound',
    loadError,
    isRetrying: loadError !== null && query.isFetching,
    isRefetching: query.isRefetching && !loadError,
    refresh: () => void refetchWithFeedback(query.refetch),
    retry: () => void query.refetch(),
  }
}
