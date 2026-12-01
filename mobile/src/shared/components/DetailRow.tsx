// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ReactNode } from 'react'
import { Platform, Pressable, StyleSheet, View } from 'react-native'
import { Icon, Text } from 'react-native-paper'

import { useAppTheme } from '@/shared/theme'

const ICON_TILE_SIZE = 40

interface DetailRowProps {
  icon: string
  label: string
  value: ReactNode
  // Makes the row a button with a chevron, e.g. a link to related details.
  onPress?: () => void
  accessibilityHint?: string
}

// One fact of a details screen: tinted icon tile, small label above a bold value.
export function DetailRow({ icon, label, value, onPress, accessibilityHint }: DetailRowProps) {
  const theme = useAppTheme()

  const content = (
    <>
      <View
        style={[
          styles.iconTile,
          { backgroundColor: theme.colors.primaryContainer, borderRadius: theme.custom.radius.chip + 4 },
        ]}
      >
        <Icon source={icon} size={20} color={theme.colors.primary} />
      </View>
      <View style={styles.text}>
        <Text variant="labelMedium" style={{ color: theme.colors.onSurfaceVariant }}>
          {label}
        </Text>
        <Text variant="bodyLarge" style={styles.value}>
          {value}
        </Text>
      </View>
      {onPress && <Icon source="chevron-right" size={24} color={theme.colors.outline} />}
    </>
  )

  if (!onPress) {
    return <View style={styles.row}>{content}</View>
  }

  return (
    <Pressable
      onPress={onPress}
      accessibilityRole="button"
      accessibilityHint={accessibilityHint}
      android_ripple={{ color: theme.colors.surfaceVariant }}
      // Android shows the ripple – a pressed background there would hide it.
      style={({ pressed }) => [
        styles.row,
        pressed && Platform.OS !== 'android' && { backgroundColor: theme.colors.surfaceVariant },
      ]}
    >
      {content}
    </Pressable>
  )
}

const styles = StyleSheet.create({
  row: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 14,
    paddingVertical: 12,
  },
  iconTile: {
    width: ICON_TILE_SIZE,
    height: ICON_TILE_SIZE,
    alignItems: 'center',
    justifyContent: 'center',
  },
  text: {
    flex: 1,
    minWidth: 0,
  },
  value: {
    fontWeight: '600',
  },
})
