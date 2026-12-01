// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Coordinates } from '@/shared/hooks/useDeviceLocation'

const EARTH_RADIUS_KM = 6371
// Web Mercator ground resolution at zoom 0 on the equator, in metres per pixel.
const METERS_PER_PIXEL_AT_ZOOM_0 = 156_543.03

const toRadians = (degrees: number) => (degrees * Math.PI) / 180

// Great-circle (haversine) distance.
export function distanceKm(a: Coordinates, b: Coordinates): number {
  const dLat = toRadians(b.latitude - a.latitude)
  const dLng = toRadians(b.longitude - a.longitude)
  const h =
    Math.sin(dLat / 2) ** 2 +
    Math.cos(toRadians(a.latitude)) * Math.cos(toRadians(b.latitude)) * Math.sin(dLng / 2) ** 2

  return 2 * EARTH_RADIUS_KM * Math.asin(Math.sqrt(h))
}

// Zoom level at which a circle of the given radius fits a view of the given width.
export function zoomForRadius(radiusKm: number, latitude: number, viewWidthPx: number): number {
  const metersPerPixel = (radiusKm * 2 * 1000) / viewWidthPx
  return Math.log2((METERS_PER_PIXEL_AT_ZOOM_0 * Math.cos(toRadians(latitude))) / metersPerPixel)
}

// API coordinates (decimal numbers or strings) – null when either is missing, not a finite number
// or out of range.
export function toCoordinates(latitude: number | string | null, longitude: number | string | null): Coordinates | null {
  if (latitude === null || longitude === null) {
    return null
  }

  const coordinates = { latitude: Number(latitude), longitude: Number(longitude) }
  const isValid =
    Number.isFinite(coordinates.latitude) &&
    Number.isFinite(coordinates.longitude) &&
    Math.abs(coordinates.latitude) <= 90 &&
    Math.abs(coordinates.longitude) <= 180

  return isValid ? coordinates : null
}
