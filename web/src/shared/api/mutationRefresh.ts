import { type AxiosError } from 'axios'

import { getProblemKind, type ProblemKind } from './problemKind'

// The record was changed or removed meanwhile – reload it, so the view shows why the change failed.
const RELOAD_ON_PROBLEMS: readonly ProblemKind[] = ['conflict', 'notFound']

// Refresh policy shared by the admin mutations: a success stays pending until everything showing the record is
// reloaded (refresh), so no view shows its old state after the dialog closes; a conflict or a missing record reloads
// it too. Returns the mutation callbacks for a given completion (e.g. closing the dialog).
export const createRefreshCallbacks =
  <TVariables>(refresh: (variables: TVariables) => Promise<unknown>) =>
  (onCompleted: () => void) => ({
    onSuccess: async (_: unknown, variables: TVariables) => {
      await refresh(variables)
      onCompleted()
    },
    onError: (error: AxiosError, variables: TVariables) => {
      if (RELOAD_ON_PROBLEMS.includes(getProblemKind(error))) {
        void refresh(variables)
      }
    },
  })
