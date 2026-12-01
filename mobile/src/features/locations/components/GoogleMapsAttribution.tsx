// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { Platform, StyleSheet, Text } from 'react-native'

import { useAppTheme } from '@/shared/theme'

// Google's required attribution colors: #5E5E5E on a light background, white on a dark one.
const LIGHT_COLOR = '#5E5E5E'
const DARK_COLOR = '#FFFFFF'

// The "Google Maps" text attribution for Places content. Google's rules fix the look, so it
// ignores the app typography: never translated, never wrapped, Roboto or the system sans-serif.
export function GoogleMapsAttribution() {
  const theme = useAppTheme()

  return (
    <Text numberOfLines={1} style={[styles.text, { color: theme.dark ? DARK_COLOR : LIGHT_COLOR }]}>
      Google Maps
    </Text>
  )
}

const styles = StyleSheet.create({
  text: {
    fontFamily: Platform.select({ android: 'Roboto', default: 'System' }),
    fontStyle: 'normal',
    fontWeight: '400',
    fontSize: 14,
    includeFontPadding: false,
  },
})
