// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { StyleSheet, View } from 'react-native'
import { useTranslation } from 'react-i18next'

import { SignInPrompt } from '@/features/auth/components/SignInPrompt'
import { useAuthStore } from '@/features/auth/stores/authStore'
import { ComingSoon } from '@/shared/components/ComingSoon'
import { ScreenHeader } from '@/shared/components/ScreenHeader'
import { useAppTheme } from '@/shared/theme'

// The favorites belong to an account: a guest is asked to sign in first.
export default function FavoritesScreen() {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const isSignedIn = useAuthStore((state) => state.status === 'authenticated')

  if (!isSignedIn) {
    return (
      <View style={[styles.screen, { backgroundColor: theme.colors.background }]}>
        <ScreenHeader title={t('common.comingSoon.favoritesTitle')} />
        <SignInPrompt
          icon="heart-outline"
          title={t('common.favorites.guestTitle')}
          message={t('common.favorites.guestBody')}
        />
      </View>
    )
  }

  return (
    <ComingSoon
      icon="heart-outline"
      title={t('common.comingSoon.favoritesTitle')}
      description={t('common.comingSoon.favorites')}
    />
  )
}

const styles = StyleSheet.create({
  screen: {
    flex: 1,
  },
})
