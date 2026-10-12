import { toCount } from '@/shared/utils/toCount'
import { toDecimal } from '@/shared/utils/toDecimal'

import {
  type AdminVenueDetailsResponse,
  type AdminVenueListItemResponse,
  type PagedResponseOfAdminVenueListItemResponse,
} from '../api/generated/models'
import {
  type Venue,
  type VenueCoordinates,
  type VenueDetails,
  type VenueDialogTarget,
  type VenuesPageData,
} from './venues.types'

// A venue has coordinates only as a pair.
const toCoordinates = (latitude: number | string | null, longitude: number | string | null): VenueCoordinates | null => {
  const lat = toDecimal(latitude)
  const lng = toDecimal(longitude)

  return lat !== null && lng !== null ? { latitude: lat, longitude: lng } : null
}

export const toVenue = ({ latitude, longitude, ...venue }: AdminVenueListItemResponse): Venue => ({
  ...venue,
  coordinates: toCoordinates(latitude, longitude),
  fixturesCount: toCount(venue.fixturesCount),
})

export const mapVenues = (response: PagedResponseOfAdminVenueListItemResponse): VenuesPageData => ({
  venues: response.items.map(toVenue),
  totalCount: toCount(response.totalCount),
})

export const toVenueDetails = (venue: AdminVenueDetailsResponse): VenueDetails => ({
  ...venue,
  coordinates: venue.coordinates && toCoordinates(venue.coordinates.latitude, venue.coordinates.longitude),
  fixturesCount: toCount(venue.fixturesCount),
})

// The list item and the details carry the same fields for the dialogs, except where the city and country are.
const toVenueDialogTarget = (
  venue: Pick<Venue, 'id' | 'name' | 'coordinates' | 'externalProvider' | 'isManuallyEdited' | 'audit' | 'fixturesCount'>,
  city: string | null,
  country: string | null,
): VenueDialogTarget => ({
  id: venue.id,
  name: venue.name,
  city,
  country,
  hasCoordinates: venue.coordinates !== null,
  externalProvider: venue.externalProvider,
  isManuallyEdited: venue.isManuallyEdited,
  isDeleted: venue.audit.isDeleted,
  fixturesCount: venue.fixturesCount,
})

export const fromVenueListItem = (venue: Venue): VenueDialogTarget => toVenueDialogTarget(venue, venue.city, venue.country)

export const fromVenueDetails = (venue: VenueDetails): VenueDialogTarget =>
  toVenueDialogTarget(venue, venue.address?.city ?? null, venue.address?.country ?? null)

// "City, Country" – whichever of them the venue has; null when it has neither.
export const formatVenuePlace = (city: string | null | undefined, country: string | null | undefined): string | null =>
  [city, country].filter(Boolean).join(', ') || null

// Coordinates as shown in the tables and cards.
export const formatCoordinates = ({ latitude, longitude }: VenueCoordinates, digits = 5): string =>
  `${latitude.toFixed(digits)}, ${longitude.toFixed(digits)}`
