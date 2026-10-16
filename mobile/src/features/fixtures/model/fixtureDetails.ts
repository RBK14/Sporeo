import { type Href } from 'expo-router'

import { type Coordinates } from '@/shared/hooks/useDeviceLocation'

import { type FixtureDetailsResponse } from '../api/generated/models'

export const FIXTURE_STATUSES = ['scheduled', 'live', 'postponed', 'cancelled', 'finished', 'unknown'] as const

export type FixtureStatus = (typeof FIXTURE_STATUSES)[number]

export interface FixtureVenue {
  id: string
  name: string
  street: string | null
  city: string | null
  country: string | null
  coordinates: Coordinates | null
}

// A fixture's details with the API's decimal strings turned into numbers.
export interface FixtureDetails {
  id: string
  name: string
  startDate: string
  status: FixtureStatus
  sportName: string
  leagueName: string | null
  seasonName: string | null
  venue: FixtureVenue | null
}

// The API sends the status as the backend enum name ("Scheduled", ...).
const toFixtureStatus = (status: string): FixtureStatus => {
  const normalized = status.toLowerCase()
  return FIXTURE_STATUSES.find((known) => known === normalized) ?? 'unknown'
}

const toCoordinates = (latitude: number | string | null, longitude: number | string | null): Coordinates | null =>
  latitude === null || longitude === null ? null : { latitude: Number(latitude), longitude: Number(longitude) }

export const toFixtureDetails = (response: FixtureDetailsResponse): FixtureDetails => ({
  id: response.id,
  name: response.name,
  startDate: response.startDate,
  status: toFixtureStatus(response.status),
  sportName: response.sport.name,
  leagueName: response.league?.name ?? null,
  seasonName: response.season?.name ?? null,
  venue: response.venue && {
    id: response.venue.id,
    name: response.venue.name,
    street: response.venue.street,
    city: response.venue.city,
    country: response.venue.country,
    coordinates: toCoordinates(response.venue.latitude, response.venue.longitude),
  },
})

// Built as unknown: the generated typed routes do not reliably list the app routes.
export const fixtureDetailsHref = (fixtureId: string): Href =>
  ({ pathname: '/fixtures/[fixtureId]', params: { fixtureId } }) as unknown as Href
