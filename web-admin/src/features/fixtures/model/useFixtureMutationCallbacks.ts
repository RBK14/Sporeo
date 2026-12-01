// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { createRefreshCallbacks } from '@/shared/api/mutationRefresh'

import { useInvalidateFixtureQueries } from './useInvalidateFixtureQueries'

// Refresh policy of every fixture mutation (edit and commands): everything showing the fixture is reloaded before
// the dialog closes.
export const useFixtureMutationCallbacks = () => {
  const invalidateFixture = useInvalidateFixtureQueries()

  return createRefreshCallbacks(({ fixtureId }: { fixtureId: string }) => invalidateFixture(fixtureId))
}
