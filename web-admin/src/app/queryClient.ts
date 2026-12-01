// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { MutationCache, QueryCache, QueryClient } from '@tanstack/react-query'

import { useAuthStore } from '@/features/auth/stores/authStore'
import { type ApiError, retryTransientFailures, SNACKBAR_ERRORS, toApiError } from '@/shared/api/apiError'
import { notify } from '@/shared/notifications/notificationStore'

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

// Every screen shows its errors itself; those of the queries no screen can show (SNACKBAR_ERRORS) go to the snackbar of
// the panel. Never a 401: the API client has already ended the session, and the sign-in page says why. Never without
// a session (the public pages show their own errors).
const notifyError = (error: unknown, meta: ErrorDisplayMeta | undefined) => {
  const apiError = toApiError(error)

  if (
    meta?.errorDisplay === SNACKBAR_ERRORS.errorDisplay &&
    apiError.kind !== 'unauthorized' &&
    useAuthStore.getState().status === 'authenticated'
  ) {
    notify.error(apiError)
  }
}

// Outside React as well: signing out clears the cached admin data.
export const queryClient = new QueryClient({
  queryCache: new QueryCache({ onError: (error, query) => notifyError(error, query.meta) }),
  mutationCache: new MutationCache({
    onError: (error, _variables, _onMutateResult, mutation) => notifyError(error, mutation.meta),
  }),
  defaultOptions: {
    queries: {
      retry: retryTransientFailures,
    },
  },
})
