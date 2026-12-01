// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type VenueDialogKind, type VenueDialogTarget } from './venues.types'

// Availability of the admin actions as documented by the Venues API. The API stays the authority – a venue changed
// meanwhile is rejected with 409 and handled as a conflict.

// Deleted venues cannot be changed.
export const canEditVenue = (venue: VenueDialogTarget): boolean => !venue.isDeleted

// Geocoding is retried only for venues without coordinates – the API skips the others.
export const canRetryVenueGeocoding = (venue: VenueDialogTarget): boolean => !venue.isDeleted && !venue.hasCoordinates

// Only provider venues locked by a manual edit can return to synchronization.
export const canUnlockVenue = (venue: VenueDialogTarget): boolean =>
  !venue.isDeleted && venue.isManuallyEdited && venue.externalProvider !== null

export const canDeleteVenue = (venue: VenueDialogTarget): boolean => !venue.isDeleted

export const canRunVenueAction = (action: VenueDialogKind, venue: VenueDialogTarget): boolean => {
  switch (action) {
    case 'edit':
    case 'location':
      return canEditVenue(venue)
    case 'retryGeocoding':
      return canRetryVenueGeocoding(venue)
    case 'unlock':
      return canUnlockVenue(venue)
    case 'delete':
      return canDeleteVenue(venue)
  }
}
