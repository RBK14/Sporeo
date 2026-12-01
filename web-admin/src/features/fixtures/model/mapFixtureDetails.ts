// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Coordinates, toCoordinates } from '@/shared/utils/coordinates'

import { type AdminFixtureDetailsResponse } from '../api/generated/models'
import { type FixtureActionState, fromFixtureDetails } from './fixtureActions'

// View-ready fixture details: the API response plus the values the page derives from it.
export interface FixtureDetails extends AdminFixtureDetailsResponse {
  actionState: FixtureActionState
  // Street, city and country of the venue joined into one line; null when the venue has none of them.
  venueAddress: string | null
  venueCoordinates: Coordinates | null
}

export const mapFixtureDetails = (fixture: AdminFixtureDetailsResponse): FixtureDetails => {
  const address = [fixture.venue?.street, fixture.venue?.city, fixture.venue?.country].filter(Boolean).join(', ')

  return {
    ...fixture,
    actionState: fromFixtureDetails(fixture),
    venueAddress: address || null,
    venueCoordinates: toCoordinates(fixture.venue?.latitude, fixture.venue?.longitude),
  }
}
