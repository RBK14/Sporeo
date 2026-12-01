// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { focusManager, MutationCache, onlineManager, QueryCache, QueryClient } from '@tanstack/react-query'
import * as Network from 'expo-network'
import { AppState, type AppStateStatus, Platform } from 'react-native'

import { notify } from '@/shared/feedback/feedbackStore'

import { type ApiError, retryTransientFailures, SNACKBAR_ERRORS, toApiError } from './apiError'

const STALE_TIME_MS = 60_000

interface ErrorDisplayMeta extends Record<string, unknown> {
  // 'snackbar' when the screen cannot show the error itself (see SNACKBAR_ERRORS).
  errorDisplay?: (typeof SNACKBAR_ERRORS)['errorDisplay']
}

declare module '@tanstack/react-query' {
  interface Register {
    defaultError: ApiError
    queryMeta: ErrorDisplayMeta
    mutationMeta: ErrorDisplayMeta
  }
}

// Every screen shows its errors itself; those of the queries no screen can show (SNACKBAR_ERRORS) go to the snackbar.
// Never a 401: that is the session's business, not the screen's.
const notifyError = (error: unknown, meta: ErrorDisplayMeta | undefined) => {
  const apiError = toApiError(error)

  if (meta?.errorDisplay === SNACKBAR_ERRORS.errorDisplay && apiError.kind !== 'unauthorized') {
    notify.error(apiError)
  }
}

export const queryClient = new QueryClient({
  queryCache: new QueryCache({ onError: (error, query) => notifyError(error, query.meta) }),
  mutationCache: new MutationCache({
    onError: (error, _variables, _onMutateResult, mutation) => notifyError(error, mutation.meta),
  }),
  defaultOptions: {
    queries: {
      staleTime: STALE_TIME_MS,
      retry: retryTransientFailures,
    },
  },
})

// React Native has no window focus/online events – bridge them from AppState and expo-network.
onlineManager.setEventListener((setOnline) => {
  const subscription = Network.addNetworkStateListener((state) => setOnline(state.isConnected !== false))
  return () => subscription.remove()
})

const onAppStateChange = (status: AppStateStatus) => {
  if (Platform.OS !== 'web') {
    focusManager.setFocused(status === 'active')
  }
}

export const subscribeToAppFocus = () => {
  const subscription = AppState.addEventListener('change', onAppStateChange)
  return () => subscription.remove()
}
