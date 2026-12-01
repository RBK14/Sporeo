// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { StyleSheet, View } from 'react-native'
import { Button, Icon, Text } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { useAppTheme } from '@/shared/theme'

interface EmptyStateProps {
  // Shown in a tile above the title – used by full-screen messages.
  icon?: string
  title?: string
  message?: string
  actionLabel?: string
  // The primary action of a full-screen message is contained, an optional one outlined.
  actionMode?: 'contained' | 'outlined'
  onAction?: () => void
}

export function EmptyState({ icon, title, message, actionLabel, actionMode = 'outlined', onAction }: EmptyStateProps) {
  const { t } = useTranslation()
  const theme = useAppTheme()

  return (
    <View style={[styles.container, icon && styles.withIcon]}>
      {icon && (
        <View
          style={[styles.iconTile, { backgroundColor: theme.colors.primaryContainer, borderRadius: theme.custom.radius.card }]}
        >
          <Icon source={icon} size={32} color={theme.colors.onPrimaryContainer} />
        </View>
      )}
      <Text variant={title ? 'titleMedium' : 'bodyMedium'} style={styles.center}>
        {title ?? t('common.states.empty')}
      </Text>
      {message && (
        <Text variant="bodyMedium" style={[styles.center, styles.message, { color: theme.colors.onSurfaceVariant }]}>
          {message}
        </Text>
      )}
      {actionLabel && onAction && (
        <Button mode={actionMode} onPress={onAction}>
          {actionLabel}
        </Button>
      )}
    </View>
  )
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    alignItems: 'center',
    justifyContent: 'center',
    gap: 8,
    padding: 24,
  },
  // Full-screen messages get more air around the icon tile.
  withIcon: {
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
  message: {
    marginBottom: 8,
  },
})
