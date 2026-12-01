// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { router } from 'expo-router'
import { StyleSheet, View } from 'react-native'
import { Button, Icon, Text } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { AppLogo } from '@/shared/components/AppLogo'
import { useAppTheme } from '@/shared/theme'

import { authHrefs } from '../model/authRoutes'

const TILE_SIZE = 84
const LOGO_SIZE = 80

interface SignInPromptProps {
  title: string
  message: string
  // In a tile like the one of ComingSoon; the app logo without it.
  icon?: string
}

// What a guest sees on a screen that needs an account: the sign-in and the sign-up, both opened in the (auth) modal,
// which brings the user back here once signed in.
export function SignInPrompt({ title, message, icon }: SignInPromptProps) {
  const { t } = useTranslation()
  const theme = useAppTheme()

  return (
    <View style={styles.content}>
      {icon ? (
        <View style={[styles.tile, { backgroundColor: theme.colors.primaryContainer }]}>
          <Icon source={icon} size={40} color={theme.colors.primary} />
        </View>
      ) : (
        <AppLogo size={LOGO_SIZE} />
      )}

      <Text variant="headlineSmall" style={styles.title} accessibilityRole="header">
        {title}
      </Text>
      <Text variant="bodyMedium" style={[styles.message, { color: theme.colors.onSurfaceVariant }]}>
        {message}
      </Text>

      <View style={styles.actions}>
        <Button
          mode="contained"
          onPress={() => router.push(authHrefs.signIn)}
          contentStyle={styles.buttonContent}
          labelStyle={styles.primaryLabel}
        >
          {t('auth.signIn.submit')}
        </Button>
        <Button mode="outlined" onPress={() => router.push(authHrefs.register)} contentStyle={styles.buttonContent}>
          {t('auth.register.submit')}
        </Button>
      </View>
    </View>
  )
}

const styles = StyleSheet.create({
  content: {
    flex: 1,
    alignItems: 'center',
    justifyContent: 'center',
    gap: 12,
    paddingHorizontal: 32,
    paddingBottom: 48,
  },
  tile: {
    width: TILE_SIZE,
    height: TILE_SIZE,
    borderRadius: 28,
    alignItems: 'center',
    justifyContent: 'center',
    marginBottom: 12,
  },
  title: {
    fontWeight: '700',
    textAlign: 'center',
    marginTop: 4,
  },
  message: {
    maxWidth: 300,
    lineHeight: 22,
    textAlign: 'center',
  },
  actions: {
    width: '100%',
    maxWidth: 320,
    gap: 10,
    marginTop: 16,
  },
  buttonContent: {
    height: 48,
  },
  primaryLabel: {
    fontWeight: '700',
  },
})
