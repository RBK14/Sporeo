// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { StyleSheet, View, type ViewProps } from 'react-native'
import { Icon, Text } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { useIsOnline } from '@/shared/hooks/useIsOnline'
import { useAppTheme } from '@/shared/theme'

interface OfflineBannerProps extends Pick<ViewProps, 'style' | 'onLayout'> {
  // Only a screen with data on it says it shows the last loaded data; without data its ErrorState says it all.
  hasData: boolean
}

// A thin strip under the header while the device is offline and the screen shows cached data. It goes away on its own
// once the connection is back, when React Query resumes the paused requests.
export function OfflineBanner({ hasData, style, onLayout }: OfflineBannerProps) {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const isOnline = useIsOnline()

  if (isOnline || !hasData) {
    return null
  }

  return (
    <View
      style={[styles.banner, { backgroundColor: theme.colors.inverseSurface }, style]}
      onLayout={onLayout}
      accessibilityRole="alert"
      accessibilityLiveRegion="polite"
    >
      <Icon source="wifi-off" size={16} color={theme.colors.inverseOnSurface} />
      <Text variant="labelMedium" style={[styles.text, { color: theme.colors.inverseOnSurface }]}>
        {t('errors.offline')}
      </Text>
    </View>
  )
}

const styles = StyleSheet.create({
  banner: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 8,
    paddingHorizontal: 16,
    paddingVertical: 6,
  },
  text: {
    flexShrink: 1,
  },
})
