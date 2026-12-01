// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type FetchStatus } from '@tanstack/react-query'

import { type ApiError, OFFLINE_ERROR } from './apiError'

interface LoadingQuery {
  data: unknown
  // The results of other filters kept while new ones load (keepPreviousData) are not data for this request.
  isPlaceholderData?: boolean
  error: ApiError | null
  fetchStatus: FetchStatus
}

// What a screen shows in place of data it does not have: the error of its request, or OFFLINE_ERROR while offline,
// when React Query pauses the request instead of failing it (it resumes on its own once the connection is back).
// Null with data on screen – a failed refresh keeps it – and while the first request is in flight.
export const loadErrorOf = ({ data, isPlaceholderData = false, error, fetchStatus }: LoadingQuery): ApiError | null => {
  if (data !== undefined && !isPlaceholderData) {
    return null
  }

  return error ?? (fetchStatus === 'paused' ? OFFLINE_ERROR : null)
}
