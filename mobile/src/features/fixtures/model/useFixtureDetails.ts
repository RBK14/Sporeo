// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { toDetailsState } from '@/shared/api/detailsQuery'

import { useGetFixtureDetails } from '../api/generated/fixturesApi'

import { toFixtureDetails } from './fixtureDetails'

// One fixture for the details screen.
export function useFixtureDetails(fixtureId: string) {
  const query = useGetFixtureDetails(fixtureId, {
    query: { select: toFixtureDetails },
  })

  const { data, ...state } = toDetailsState(query)
  return { fixture: data, ...state }
}
