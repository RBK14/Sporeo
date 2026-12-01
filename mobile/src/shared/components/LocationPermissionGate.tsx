// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ReactNode } from 'react'
import { Linking } from 'react-native'
import { useTranslation } from 'react-i18next'

import { type Coordinates, useDeviceLocation } from '@/shared/hooks/useDeviceLocation'

import { EmptyState } from './EmptyState'
import { LoadingState } from './LoadingState'

interface LocationPermissionGateProps {
  // Rendered only once the permission is granted and the device position is known.
  children: (position: Coordinates) => ReactNode
}

// Blocks the screen until the app may use the device location.
export function LocationPermissionGate({ children }: LocationPermissionGateProps) {
  const { t } = useTranslation()
  const location = useDeviceLocation()

  if (location.status === 'pending' || location.isLocating) {
    return <LoadingState />
  }

  if (location.status === 'denied') {
    return location.canAskAgain ? (
      <EmptyState
        icon="map-marker-off-outline"
        title={t('common.location.title')}
        message={t('common.location.body')}
        actionLabel={t('common.location.grant')}
        actionMode="contained"
        onAction={location.requestPermission}
      />
    ) : (
      <EmptyState
        icon="map-marker-off-outline"
        title={t('common.location.title')}
        message={t('common.location.blockedBody')}
        actionLabel={t('common.location.openSettings')}
        actionMode="contained"
        onAction={() => void Linking.openSettings()}
      />
    )
  }

  if (!location.position) {
    return (
      <EmptyState
        icon="crosshairs-question"
        title={t('common.location.unavailableTitle')}
        message={t('common.location.unavailableBody')}
        actionLabel={t('common.states.retry')}
        actionMode="contained"
        onAction={location.retry}
      />
    )
  }

  return children(location.position)
}
