import { Linking, Platform } from 'react-native'

import { type Coordinates } from '@/shared/hooks/useDeviceLocation'

export interface DirectionsTarget {
  // Shown as the pin label in the maps app.
  label: string
  // Preferred – without coordinates the maps app searches for the address instead.
  coordinates: Coordinates | null
  address: string
}

const googleMapsSearchUrl = (query: string) =>
  `https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(query)}`

const directionsUrl = ({ label, coordinates, address }: DirectionsTarget): string => {
  if (!coordinates) {
    return Platform.OS === 'ios'
      ? `https://maps.apple.com/?q=${encodeURIComponent([label, address].filter(Boolean).join(', '))}`
      : googleMapsSearchUrl([label, address].filter(Boolean).join(', '))
  }

  const point = `${coordinates.latitude},${coordinates.longitude}`

  // geo: lets the user pick any installed maps app on Android; iOS hands the universal link to Apple Maps.
  return Platform.OS === 'ios'
    ? `https://maps.apple.com/?ll=${point}&q=${encodeURIComponent(label)}`
    : `geo:${point}?q=${point}(${encodeURIComponent(label)})`
}

// Opens the place in the device's maps app, falling back to Google Maps in the browser.
export const openDirections = async (target: DirectionsTarget): Promise<void> => {
  try {
    await Linking.openURL(directionsUrl(target))
  } catch {
    // No app handles geo: (rare on Android) – the web map always works.
    const { coordinates, label, address } = target
    await Linking.openURL(
      googleMapsSearchUrl(
        coordinates ? `${coordinates.latitude},${coordinates.longitude}` : [label, address].filter(Boolean).join(', '),
      ),
    )
  }
}
