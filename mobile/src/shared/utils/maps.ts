// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { Linking, Platform } from 'react-native'

import { type Coordinates } from '@/shared/hooks/useDeviceLocation'

import { joinAddress } from './formatters'

export interface DirectionsTarget {
  // Shown as the destination name in Apple Maps.
  label: string
  // Preferred – without coordinates the maps app routes to the address instead.
  coordinates: Coordinates | null
  address: string
}

const destinationOf = ({ coordinates, label, address }: DirectionsTarget): string =>
  coordinates ? `${coordinates.latitude},${coordinates.longitude}` : joinAddress(label, address)

// Opens a route to the place, not just its pin. Works in the Google Maps app or, without it, in the browser.
const googleDirectionsUrl = (target: DirectionsTarget) =>
  `https://www.google.com/maps/dir/?api=1&destination=${encodeURIComponent(destinationOf(target))}`

const directionsUrl = (target: DirectionsTarget): string =>
  Platform.OS === 'ios'
    ? `https://maps.apple.com/?daddr=${encodeURIComponent(destinationOf(target))}&q=${encodeURIComponent(target.label)}`
    : googleDirectionsUrl(target)

// Starts directions to the place in the device's maps app, falling back to Google Maps.
// Resolves to false when nothing could open the link – callers tell the user instead of failing silently.
export const openDirections = async (target: DirectionsTarget): Promise<boolean> => {
  try {
    await Linking.openURL(directionsUrl(target))
    return true
  } catch {
    try {
      await Linking.openURL(googleDirectionsUrl(target))
      return true
    } catch {
      return false
    }
  }
}
