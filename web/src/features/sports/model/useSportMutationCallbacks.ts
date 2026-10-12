import { type AxiosError } from 'axios'

import { getProblemKind, type ProblemKind } from '@/shared/api/problemKind'

import { useInvalidateSportQueries } from './useInvalidateSportQueries'

// The sport was changed or removed meanwhile – reload it, so the list shows why the change failed.
const RELOAD_ON_PROBLEMS: readonly ProblemKind[] = ['conflict', 'notFound']

// Refresh policy shared by every sport mutation (create, rename, delete). A success stays pending until everything
// showing the sport is reloaded, so the list never shows its old state after the dialog closes.
export const useSportMutationCallbacks = () => {
  const invalidateSports = useInvalidateSportQueries()

  return (onCompleted: () => void) => ({
    onSuccess: async () => {
      await invalidateSports()
      onCompleted()
    },
    onError: (error: AxiosError) => {
      if (RELOAD_ON_PROBLEMS.includes(getProblemKind(error))) {
        void invalidateSports()
      }
    },
  })
}
