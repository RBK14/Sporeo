import { Image, type ImageStyle, type StyleProp } from 'react-native'

import logoMark from '../../../assets/images/logo-mark.png'

// Source mark is 503×516.
const ASPECT_RATIO = 503 / 516

interface AppLogoProps {
  size?: number
  style?: StyleProp<ImageStyle>
}

export function AppLogo({ size = 96, style }: AppLogoProps) {
  return (
    <Image
      source={logoMark}
      style={[{ height: size, width: size * ASPECT_RATIO }, style]}
      resizeMode="contain"
      accessibilityRole="image"
      accessibilityLabel="Sporeo"
    />
  )
}
