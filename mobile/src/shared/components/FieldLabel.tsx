// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type PropsWithChildren } from 'react'
import { StyleSheet } from 'react-native'
import { Text } from 'react-native-paper'

import { useAppTheme } from '@/shared/theme'

// Small uppercase caption above a filter or form field.
export function FieldLabel({ children }: PropsWithChildren) {
  const theme = useAppTheme()

  return (
    <Text variant="labelSmall" style={[styles.label, { color: theme.colors.onSurfaceVariant }]}>
      {children}
    </Text>
  )
}

const styles = StyleSheet.create({
  label: {
    fontWeight: '700',
    letterSpacing: 0.7,
    textTransform: 'uppercase',
  },
})
