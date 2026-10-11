import { type AxiosError } from 'axios'

import { getProblemKind, type ProblemKind } from '@/shared/api/problemKind'

import { useInvalidateFixtureQueries } from './useInvalidateFixtureQueries'

// The fixture was changed or removed meanwhile – reload it, so the view shows why the change failed.
const RELOAD_ON_PROBLEMS: readonly ProblemKind[] = ['conflict', 'notFound']

// Refresh policy shared by every fixture mutation (edit and commands). A success stays pending until everything
// showing the fixture is reloaded, so the fixture never shows its old state after the dialog closes.
export const useFixtureMutationCallbacks = () => {
  const invalidateFixture = useInvalidateFixtureQueries()

  return (onCompleted: () => void) => ({
    onSuccess: async (_: unknown, { fixtureId }: { fixtureId: string }) => {
      await invalidateFixture(fixtureId)
      onCompleted()
    },
    onError: (error: AxiosError, { fixtureId }: { fixtureId: string }) => {
      if (RELOAD_ON_PROBLEMS.includes(getProblemKind(error))) {
        void invalidateFixture(fixtureId)
      }
    },
  })
}
