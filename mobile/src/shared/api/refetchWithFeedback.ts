// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type QueryObserverResult } from '@tanstack/react-query'

import { notify } from '@/shared/feedback/feedbackStore'

import { type ApiError } from './apiError'

// A refetch the user asked for (pull-to-refresh). When it fails while the screen still shows loaded data, the snackbar
// says so and offers to retry; without data (or with the placeholder of other filters) the screen's ErrorState shows
// the failure instead. Background refetches stay silent: the loaded data stays and React Query retries later.
export const refetchWithFeedback = async <TData>(
  refetch: () => Promise<QueryObserverResult<TData, ApiError>>,
): Promise<void> => {
  const result = await refetch()

  if (result.isError && result.data !== undefined && !result.isPlaceholderData) {
    notify.error(result.error, {
      key: 'errors.refreshFailed',
      action: { label: 'errors.retryAction', onPress: () => void refetchWithFeedback(refetch) },
    })
  }
}
