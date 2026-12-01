// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { toDecimal } from './toDecimal'

export interface Coordinates {
  latitude: number
  longitude: number
}

// Coordinates exist only as a pair; null when either value is missing or invalid.
export const toCoordinates = (
  latitude: number | string | null | undefined,
  longitude: number | string | null | undefined,
): Coordinates | null => {
  const lat = toDecimal(latitude)
  const lng = toDecimal(longitude)

  return lat !== null && lng !== null ? { latitude: lat, longitude: lng } : null
}

// "lat, lng" as shown in the tables and cards.
export const formatCoordinates = ({ latitude, longitude }: Coordinates, digits = 5): string =>
  `${latitude.toFixed(digits)}, ${longitude.toFixed(digits)}`
