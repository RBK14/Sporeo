// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

// View types of the venues pages. Venues are used as returned by the API, with their counts and coordinates
// normalized in mapVenues.
import { type ExternalProviderResponse } from '@/shared/api/generated/models'
import { type Coordinates } from '@/shared/utils/coordinates'

import { type AdminVenueDetailsResponse, type AdminVenueListItemResponse } from '../api/generated/models'

export interface Venue extends Omit<AdminVenueListItemResponse, 'latitude' | 'longitude' | 'fixturesCount'> {
  // Null until the venue is geocoded or its location is set manually.
  coordinates: Coordinates | null
  fixturesCount: number
}

export interface VenuesPageData {
  venues: Venue[]
  // Number of venues matching the filters across all pages.
  totalCount: number
}

export interface VenueDetails extends Omit<AdminVenueDetailsResponse, 'coordinates' | 'fixturesCount'> {
  coordinates: Coordinates | null
  fixturesCount: number
}

// Commands confirmed in a dialog and sent without a form.
export type VenueCommand = 'retryGeocoding' | 'unlock' | 'delete'

// The edit dialog corrects the name, the location dialog sets the address and coordinates.
export type VenueDialogKind = 'edit' | 'location' | VenueCommand

// What the dialogs and the action rules need to know about a venue – available both on a list row and on the
// details page.
export interface VenueDialogTarget {
  id: string
  name: string
  city: string | null
  country: string | null
  hasCoordinates: boolean
  externalProvider: ExternalProviderResponse | null
  isManuallyEdited: boolean
  isDeleted: boolean
  fixturesCount: number
}

// The dialog opened for a venue.
export interface VenueDialog {
  kind: VenueDialogKind
  venue: VenueDialogTarget
}
