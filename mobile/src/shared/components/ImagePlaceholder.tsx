// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type StyleProp, StyleSheet, View, type ViewStyle } from 'react-native'
import { Icon } from 'react-native-paper'

import { useAppTheme } from '@/shared/theme'

interface ImagePlaceholderProps {
  icon: string
  accessibilityLabel?: string
  style?: StyleProp<ViewStyle>
}

// Stand-in for a missing photo: a tinted tile with a centred icon.
export function ImagePlaceholder({ icon, accessibilityLabel, style }: ImagePlaceholderProps) {
  const theme = useAppTheme()

  return (
    <View
      style={[styles.container, { backgroundColor: theme.colors.primaryContainer }, style]}
      accessibilityRole="image"
      accessibilityLabel={accessibilityLabel}
    >
      <Icon source={icon} size={36} color={theme.colors.onPrimaryContainer} />
    </View>
  )
}

const styles = StyleSheet.create({
  container: {
    alignItems: 'center',
    justifyContent: 'center',
    overflow: 'hidden',
  },
})
