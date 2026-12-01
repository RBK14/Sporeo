// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ReactNode } from 'react'
import { StyleSheet, View } from 'react-native'
import { Icon, Text } from 'react-native-paper'

import { useAppTheme } from '@/shared/theme'

interface AuthNoticeProps {
  icon: string
  title: string
  message: string
  // The actions under the message, e.g. "Back to sign-in".
  children?: ReactNode
}

// What the card of an auth screen shows instead of its form once the form is done, e.g. "Check your inbox".
// Same icon tile as EmptyState.
export function AuthNotice({ icon, title, message, children }: AuthNoticeProps) {
  const theme = useAppTheme()

  return (
    <View style={styles.notice} accessibilityLiveRegion="polite">
      <View
        style={[
          styles.iconTile,
          { backgroundColor: theme.colors.primaryContainer, borderRadius: theme.custom.radius.card },
        ]}
      >
        <Icon source={icon} size={32} color={theme.colors.onPrimaryContainer} />
      </View>
      <Text variant="titleMedium" style={styles.center} accessibilityRole="header">
        {title}
      </Text>
      <Text variant="bodyMedium" style={[styles.center, { color: theme.colors.onSurfaceVariant }]}>
        {message}
      </Text>
      {children && <View style={styles.actions}>{children}</View>}
    </View>
  )
}

const styles = StyleSheet.create({
  notice: {
    alignItems: 'center',
    gap: 10,
    paddingVertical: 8,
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
  actions: {
    alignSelf: 'stretch',
    gap: 8,
    marginTop: 8,
  },
})
