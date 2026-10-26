import { type ApiError, type ApiErrorKind, INLINE_ERRORS } from './apiError'

// The record was changed or removed meanwhile – reload it, so the view shows why the change failed.
const RELOAD_ON_KINDS: readonly ApiErrorKind[] = ['conflict', 'notFound']

// Refresh policy shared by the admin mutations: a success stays pending until everything showing the record is
// reloaded (refresh), so no view shows its old state after the dialog closes; a conflict or a missing record reloads
// it too. Returns the mutation callbacks for a given completion (e.g. closing the dialog), which gets the response.
// The admin mutations are sent from dialogs, which show their errors, so the snackbar of the panel does not.
export const createRefreshCallbacks =
  <TVariables>(refresh: (variables: TVariables) => Promise<unknown>) =>
  <TData = unknown>(onCompleted: (data: TData) => void) => ({
    meta: INLINE_ERRORS,
    onSuccess: async (data: TData, variables: TVariables) => {
      await refresh(variables)
      onCompleted(data)
    },
    onError: (error: ApiError, variables: TVariables) => {
      if (RELOAD_ON_KINDS.includes(error.kind)) {
        void refresh(variables)
      }
    },
  })
