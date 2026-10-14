import { type PropsWithChildren } from 'react'
import { ImageBackground, type StyleProp, StyleSheet, useColorScheme, type ViewStyle } from 'react-native'

import backgroundLight from '../../../assets/images/background-light.jpg'
import backgroundDark from '../../../assets/images/background-dark.jpg'

interface BrandBackgroundProps extends PropsWithChildren {
  style?: StyleProp<ViewStyle>
}

// Full-screen brand gradient for auth / onboarding screens – follows the device colour scheme.
export function BrandBackground({ children, style }: BrandBackgroundProps) {
  const isDark = useColorScheme() === 'dark'

  return (
    <ImageBackground
      source={isDark ? backgroundDark : backgroundLight}
      style={[styles.container, style]}
      resizeMode="cover"
    >
      {children}
    </ImageBackground>
  )
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
  },
})
