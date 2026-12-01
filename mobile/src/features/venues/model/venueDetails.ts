// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Href } from 'expo-router'

import { type Coordinates } from '@/shared/hooks/useDeviceLocation'
import { joinAddress } from '@/shared/utils/formatters'
import { toCoordinates } from '@/shared/utils/geo'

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
  coordinates: toCoordinates(response.latitude, response.longitude),
})

// "City, Country" – whichever parts are known.
export const formatLocality = ({ city, country }: Pick<VenueDetails, 'city' | 'country'>): string =>
  joinAddress(city, country)

export const venueDetailsHref = (venueId: string): Href => ({ pathname: '/venues/[venueId]', params: { venueId } })
