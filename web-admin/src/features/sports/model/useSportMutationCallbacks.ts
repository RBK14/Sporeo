// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { createRefreshCallbacks } from '@/shared/api/mutationRefresh'

import { useInvalidateSportQueries } from './useInvalidateSportQueries'

// Refresh policy of every sport mutation (create, rename, delete): the sports list and the sport's details are
// reloaded before the dialog closes. A sport being created has no id yet.
export const useSportMutationCallbacks = () => {
  const invalidateSport = useInvalidateSportQueries()

  return createRefreshCallbacks(({ sportId }: { sportId?: string }) => invalidateSport(sportId))
}
