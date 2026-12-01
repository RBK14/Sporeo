// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { Image, type ImageStyle, type StyleProp } from 'react-native'

import { useAppTheme } from '@/shared/theme'

import appIcon from '../../../assets/images/icon.png'
import logoMark from '../../../assets/images/logo-mark.png'

// Source mark is 503×516.
const MARK_ASPECT_RATIO = 503 / 516
// Corner rounding of the app icon, relative to its size.
const ICON_CORNER_RATIO = 0.22

interface AppLogoProps {
  // Height of the logo.
  size?: number
  style?: StyleProp<ImageStyle>
}

// Light theme: the app icon with its gradient background. Dark theme: the bare colour mark.
export function AppLogo({ size = 96, style }: AppLogoProps) {
  const theme = useAppTheme()

  return (
    <Image
      source={theme.dark ? logoMark : appIcon}
      style={[
        theme.dark
          ? { height: size, width: size * MARK_ASPECT_RATIO }
          : { height: size, width: size, borderRadius: size * ICON_CORNER_RATIO },
        style,
      ]}
      resizeMode="contain"
      accessibilityRole="image"
      accessibilityLabel="Sporeo"
    />
  )
}
