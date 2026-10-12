import { toDecimal } from '@/shared/utils/toDecimal'

import { type AdminFixtureDetailsResponse } from '../api/generated/models'
import { type FixtureActionState, fromFixtureDetails } from './fixtureActions'

export interface FixtureCoordinates {
  latitude: number
  longitude: number
}

// View-ready fixture details: the API response plus the values the page derives from it.
export interface FixtureDetails extends AdminFixtureDetailsResponse {
  actionState: FixtureActionState
  // Street, city and country of the venue joined into one line; null when the venue has none of them.
  venueAddress: string | null
  venueCoordinates: FixtureCoordinates | null
}

export const mapFixtureDetails = (fixture: AdminFixtureDetailsResponse): FixtureDetails => {
  const latitude = toDecimal(fixture.venue?.latitude)
  const longitude = toDecimal(fixture.venue?.longitude)
  const address = [fixture.venue?.street, fixture.venue?.city, fixture.venue?.country].filter(Boolean).join(', ')

  return {
    ...fixture,
    actionState: fromFixtureDetails(fixture),
    venueAddress: address || null,
    venueCoordinates: latitude !== null && longitude !== null ? { latitude, longitude } : null,
  }
}
