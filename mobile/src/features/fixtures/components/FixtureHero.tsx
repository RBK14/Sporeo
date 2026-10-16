import { StyleSheet, View } from 'react-native'
import { IconButton } from 'react-native-paper'
import { useSafeAreaInsets } from 'react-native-safe-area-context'
import { useTranslation } from 'react-i18next'

import { useAppTheme } from '@/shared/theme'

import { FixtureImage } from './FixtureImage'

const IMAGE_HEIGHT = 220

interface FixtureHeroProps {
  sportName: string
  // Not provided by the API yet – the slot shows the sport placeholder until it is.
  imageUrl?: string | null
  onBack: () => void
}

// Full-bleed event photo under the status bar, with the back button floating in the top safe area.
export function FixtureHero({ sportName, imageUrl, onBack }: FixtureHeroProps) {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const insets = useSafeAreaInsets()

  return (
    <View>
      <FixtureImage sportName={sportName} imageUrl={imageUrl} style={{ height: insets.top + IMAGE_HEIGHT }} />
      <IconButton
        icon="arrow-left"
        mode="contained"
        onPress={onBack}
        accessibilityLabel={t('common.actions.back')}
        containerColor={theme.colors.surface}
        iconColor={theme.colors.onSurface}
        style={[styles.back, { top: insets.top + 8, left: insets.left + 8 }]}
      />
    </View>
  )
}

const styles = StyleSheet.create({
  back: {
    position: 'absolute',
    margin: 0,
    opacity: 0.92,
  },
})
