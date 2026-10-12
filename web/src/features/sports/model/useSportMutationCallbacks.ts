import { type AxiosError } from 'axios'

import { getProblemKind, type ProblemKind } from '@/shared/api/problemKind'

import { useInvalidateSportQueries } from './useInvalidateSportQueries'

// The sport was changed or removed meanwhile – reload it, so the view shows why the change failed.
const RELOAD_ON_PROBLEMS: readonly ProblemKind[] = ['conflict', 'notFound']

// Refresh policy shared by every sport mutation (create, rename, delete). A success stays pending until the sports
// list and the sport's details are reloaded, so neither shows its old state after the dialog closes.
export const useSportMutationCallbacks = () => {
  const invalidateSport = useInvalidateSportQueries()

  // A sport being created has no id yet.
  return (onCompleted: () => void) => ({
    onSuccess: async (_: unknown, { sportId }: { sportId?: string }) => {
      await invalidateSport(sportId)
      onCompleted()
    },
    onError: (error: AxiosError, { sportId }: { sportId?: string }) => {
      if (RELOAD_ON_PROBLEMS.includes(getProblemKind(error))) {
        void invalidateSport(sportId)
      }
    },
  })
}
