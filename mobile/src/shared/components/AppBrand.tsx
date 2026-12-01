// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { StyleSheet, View } from 'react-native'
import { Text } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { useAppTheme } from '@/shared/theme'

import { AppLogo } from './AppLogo'

// Logo mark with the app name – the title of the Home header.
export function AppBrand() {
  const { t } = useTranslation()
  const theme = useAppTheme()

  return (
    <View style={styles.brand} accessibilityRole="header">
      <AppLogo size={theme.custom.size.headerControl} />
      <Text variant="titleLarge" numberOfLines={1} style={styles.name}>
        {t('common.appName')}
      </Text>
    </View>
  )
}

const styles = StyleSheet.create({
  brand: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 10,
  },
  name: {
    fontWeight: '800',
    // Android pads the text box above the glyphs, which pushes them off the logo's centre.
    includeFontPadding: false,
  },
})
