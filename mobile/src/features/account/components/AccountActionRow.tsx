// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { Platform, Pressable, StyleSheet, View } from 'react-native'
import { Icon, Text } from 'react-native-paper'

import { useAppTheme } from '@/shared/theme'

const ICON_TILE_SIZE = 40

interface AccountActionRowProps {
  icon: string
  label: string
  // A short line under the label, e.g. "Only on this device."
  description?: string
  onPress: () => void
  // An action that removes something for good is in the colours of an error.
  isDestructive?: boolean
  // Opens a page outside the app, so the hint is an arrow out instead of a chevron.
  isExternal?: boolean
}

// One action of the profile: tinted icon tile, label and description, chevron – the look of DetailRow.
export function AccountActionRow({
  icon,
  label,
  description,
  onPress,
  isDestructive = false,
  isExternal = false,
}: AccountActionRowProps) {
  const theme = useAppTheme()

  return (
    <Pressable
      onPress={onPress}
      accessibilityRole="button"
      accessibilityHint={description}
      android_ripple={{ color: theme.colors.surfaceVariant }}
      // Android shows the ripple – a pressed background there would hide it.
      style={({ pressed }) => [
        styles.row,
        pressed && Platform.OS !== 'android' && { backgroundColor: theme.colors.surfaceVariant },
      ]}
    >
      <View
        style={[
          styles.iconTile,
          {
            backgroundColor: isDestructive ? theme.colors.errorContainer : theme.colors.primaryContainer,
            borderRadius: theme.custom.radius.chip + 4,
          },
        ]}
      >
        <Icon source={icon} size={20} color={isDestructive ? theme.colors.onErrorContainer : theme.colors.primary} />
      </View>
      <View style={styles.text}>
        <Text variant="bodyLarge" style={[styles.label, isDestructive && { color: theme.colors.error }]}>
          {label}
        </Text>
        {description ? (
          <Text variant="bodySmall" style={{ color: theme.colors.onSurfaceVariant }}>
            {description}
          </Text>
        ) : null}
      </View>
      <Icon source={isExternal ? 'open-in-new' : 'chevron-right'} size={24} color={theme.colors.outline} />
    </Pressable>
  )
}

const styles = StyleSheet.create({
  row: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 14,
    paddingHorizontal: 16,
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
    gap: 2,
  },
  label: {
    fontWeight: '600',
  },
})
