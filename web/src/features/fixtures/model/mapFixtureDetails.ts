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

// Decimals may come as strings (OpenAPI `number | string`).
const toNumber = (value: number | string | null): number | null => {
  if (value === null || value === '') {
    return null
  }

  const number = Number(value)
  return Number.isFinite(number) ? number : null
}

export const mapFixtureDetails = (fixture: AdminFixtureDetailsResponse): FixtureDetails => {
  const latitude = toNumber(fixture.venue?.latitude ?? null)
  const longitude = toNumber(fixture.venue?.longitude ?? null)
  const address = [fixture.venue?.street, fixture.venue?.city, fixture.venue?.country].filter(Boolean).join(', ')

  return {
    ...fixture,
    actionState: fromFixtureDetails(fixture),
    venueAddress: address || null,
    venueCoordinates: latitude !== null && longitude !== null ? { latitude, longitude } : null,
  }
}
