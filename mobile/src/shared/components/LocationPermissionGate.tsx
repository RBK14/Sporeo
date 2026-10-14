import { type ReactNode } from 'react'
import { Linking, StyleSheet, View } from 'react-native'
import { Button, Icon, Text } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { type Coordinates, useDeviceLocation } from '@/shared/hooks/useDeviceLocation'
import { useAppTheme } from '@/shared/theme'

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
      <GateMessage
        icon="map-marker-off-outline"
        title={t('common.location.title')}
        message={t('common.location.body')}
        actionLabel={t('common.location.grant')}
        onAction={location.requestPermission}
      />
    ) : (
      <GateMessage
        icon="map-marker-off-outline"
        title={t('common.location.title')}
        message={t('common.location.blockedBody')}
        actionLabel={t('common.location.openSettings')}
        onAction={() => void Linking.openSettings()}
      />
    )
  }

  if (!location.position) {
    return (
      <GateMessage
        icon="crosshairs-question"
        title={t('common.location.unavailableTitle')}
        message={t('common.location.unavailableBody')}
        actionLabel={t('common.states.retry')}
        onAction={location.retry}
      />
    )
  }

  return children(location.position)
}

interface GateMessageProps {
  icon: string
  title: string
  message: string
  actionLabel: string
  onAction: () => void
}

function GateMessage({ icon, title, message, actionLabel, onAction }: GateMessageProps) {
  const theme = useAppTheme()

  return (
    <View style={styles.container}>
      <View style={[styles.iconTile, { backgroundColor: theme.colors.primaryContainer, borderRadius: theme.custom.radius.card }]}>
        <Icon source={icon} size={32} color={theme.colors.onPrimaryContainer} />
      </View>
      <Text variant="titleMedium" style={styles.center}>
        {title}
      </Text>
      <Text variant="bodyMedium" style={[styles.center, { color: theme.colors.onSurfaceVariant }]}>
        {message}
      </Text>
      <Button mode="contained" onPress={onAction} style={styles.action}>
        {actionLabel}
      </Button>
    </View>
  )
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    alignItems: 'center',
    justifyContent: 'center',
    gap: 12,
    padding: 32,
  },
  iconTile: {
    width: 72,
    height: 72,
    alignItems: 'center',
    justifyContent: 'center',
    marginBottom: 4,
  },
  center: {
    textAlign: 'center',
  },
  action: {
    marginTop: 8,
  },
})
