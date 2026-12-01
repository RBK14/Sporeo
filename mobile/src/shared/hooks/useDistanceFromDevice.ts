// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { distanceKm } from '@/shared/utils/geo'

import { type Coordinates, useDeviceLocation } from './useDeviceLocation'

// Distance from the device to a place, or null when either position is unknown.
// Never prompts for the location permission – details screens show the distance only when it is already known.
export function useDistanceFromDevice(target: Coordinates | null): number | null {
  const { position } = useDeviceLocation({ askForPermission: false })

  return position && target ? distanceKm(position, target) : null
}
