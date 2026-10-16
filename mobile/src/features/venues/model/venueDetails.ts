import { type Href } from 'expo-router'

import { type Coordinates } from '@/shared/hooks/useDeviceLocation'

import { type VenueDetailsResponse } from '../api/generated/models'

// A venue's details with the API's decimal strings turned into numbers.
export interface VenueDetails {
  id: string
  name: string
  street: string | null
  city: string | null
  country: string | null
  coordinates: Coordinates | null
}

export const toVenueDetails = (response: VenueDetailsResponse): VenueDetails => ({
  id: response.id,
  name: response.name,
  street: response.street,
  city: response.city,
  country: response.country,
  coordinates:
    response.latitude === null || response.longitude === null
      ? null
      : { latitude: Number(response.latitude), longitude: Number(response.longitude) },
})

// "City, Country" – whichever parts are known.
export const formatLocality = ({ city, country }: Pick<VenueDetails, 'city' | 'country'>): string =>
  [city, country].filter(Boolean).join(', ')

// Built as unknown: the generated typed routes do not reliably list the app routes.
export const venueDetailsHref = (venueId: string): Href =>
  ({ pathname: '/venues/[venueId]', params: { venueId } }) as unknown as Href
