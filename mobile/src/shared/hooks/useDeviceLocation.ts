// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useQuery } from '@tanstack/react-query'
import * as Location from 'expo-location'
import { useEffect } from 'react'

export interface Coordinates {
  latitude: number
  longitude: number
}

export type LocationPermission = 'pending' | 'granted' | 'denied'

// A cached fix younger than this is good enough to search events around.
const LAST_KNOWN_MAX_AGE_MS = 5 * 60_000
const POSITION_STALE_TIME_MS = 5 * 60_000

// getCurrentPositionAsync can wait forever without a fix (indoors, emulators) – give up after this.
const CURRENT_POSITION_TIMEOUT_MS = 10_000

const withTimeout = <T>(promise: Promise<T>, ms: number): Promise<T | null> =>
  Promise.race([promise, new Promise<null>((resolve) => setTimeout(() => resolve(null), ms))])

const getDevicePosition = async (): Promise<Coordinates> => {
  const position =
    (await Location.getLastKnownPositionAsync({ maxAge: LAST_KNOWN_MAX_AGE_MS })) ??
    (await withTimeout(
      // Balanced uses network location only – no fix without Wi-Fi/cell positioning (e.g. emulators); High adds GPS.
      // Rejects when location services are off – fall through to the old fix instead of failing.
      Location.getCurrentPositionAsync({ accuracy: Location.Accuracy.High }).catch(() => null),
      CURRENT_POSITION_TIMEOUT_MS,
    )) ??
    // An old fix still beats no results at all.
    (await Location.getLastKnownPositionAsync())

  if (!position) {
    throw new Error('The device position is unavailable.')
  }

  return { latitude: position.coords.latitude, longitude: position.coords.longitude }
}

// Foreground location permission plus the device position. The position lives in the query
// cache, so every screen that asks for it shares one fix.
// `askForPermission: false` only uses a permission granted before – for screens where the position is a nice-to-have.
export function useDeviceLocation({ askForPermission = true }: { askForPermission?: boolean } = {}) {
  const [permission, requestPermission] = Location.useForegroundPermissions()
  const isGranted = permission?.granted === true

  const positionQuery = useQuery({
    queryKey: ['device-location'],
    queryFn: getDevicePosition,
    enabled: isGranted,
    staleTime: POSITION_STALE_TIME_MS,
    retry: 1,
  })

  const isUndetermined = permission?.status === Location.PermissionStatus.UNDETERMINED

  // The app is built around nearby events – ask straight away instead of showing the gate first.
  useEffect(() => {
    if (isUndetermined && askForPermission) {
      void requestPermission()
    }
  }, [isUndetermined, askForPermission, requestPermission])

  const status: LocationPermission = !permission || isUndetermined ? 'pending' : isGranted ? 'granted' : 'denied'

  return {
    status,
    // Undetermined permission can still be asked for – only a hard "deny" sends the user to settings.
    canAskAgain: permission?.canAskAgain ?? true,
    position: positionQuery.data ?? null,
    isLocating: isGranted && positionQuery.isPending,
    isError: positionQuery.isError,
    requestPermission: () => void requestPermission(),
    retry: () => void positionQuery.refetch(),
  }
}
