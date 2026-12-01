// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type PropsWithChildren } from 'react'
import { Image, type StyleProp, StyleSheet, useColorScheme, View, type ViewStyle } from 'react-native'

import backgroundLight from '../../../assets/images/background-light.jpg'
import backgroundDark from '../../../assets/images/background-dark.jpg'

interface BrandBackgroundProps extends PropsWithChildren {
  style?: StyleProp<ViewStyle>
}

// Full-screen brand gradient for auth / onboarding screens – follows the device colour scheme.
// A View with an image behind the content – ImageBackground is deprecated since React Native 0.88.
export function BrandBackground({ children, style }: BrandBackgroundProps) {
  const isDark = useColorScheme() === 'dark'

  return (
    <View style={[styles.container, style]}>
      <Image source={isDark ? backgroundDark : backgroundLight} style={StyleSheet.absoluteFill} resizeMode="cover" />
      {children}
    </View>
  )
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
  },
})
