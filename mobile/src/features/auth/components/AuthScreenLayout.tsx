// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useNavigation } from 'expo-router'
import { StatusBar } from 'expo-status-bar'
import { type PropsWithChildren, type ReactNode } from 'react'
import { KeyboardAvoidingView, Platform, ScrollView, StyleSheet, View } from 'react-native'
import { IconButton, Surface, Text } from 'react-native-paper'
import { useSafeAreaInsets } from 'react-native-safe-area-context'
import { useTranslation } from 'react-i18next'

import { AppLogo } from '@/shared/components/AppLogo'
import { BrandBackground } from '@/shared/components/BrandBackground'
import { colors, useAppTheme } from '@/shared/theme'

interface AuthScreenLayoutProps extends PropsWithChildren {
  title: string
  subtitle: string
  // Under the card, e.g. the link to the other auth screen.
  footer?: ReactNode
}

const LOGO_SIZE = 64

// The frame of the auth screens: the brand background, the logo and the heading in white (both backgrounds are dark
// enough), and the form on a card in the colours of the theme. Scrolls above the keyboard.
export function AuthScreenLayout({ title, subtitle, footer, children }: AuthScreenLayoutProps) {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const insets = useSafeAreaInsets()
  const navigation = useNavigation()

  // The whole (auth) modal, not only this screen of it.
  const close = () => (navigation.getParent() ?? navigation).goBack()

  return (
    <BrandBackground>
      <StatusBar style="light" />
      <KeyboardAvoidingView style={styles.fill} behavior={Platform.OS === 'ios' ? 'padding' : 'height'}>
        <ScrollView
          keyboardShouldPersistTaps="handled"
          contentContainerStyle={[
            styles.scroll,
            {
              paddingTop: insets.top + 8,
              paddingBottom: insets.bottom + 24,
              paddingLeft: insets.left + 20,
              paddingRight: insets.right + 20,
            },
          ]}
        >
          <View style={styles.topBar}>
            <IconButton
              icon="close"
              iconColor={colors.common.white}
              onPress={close}
              accessibilityLabel={t('auth.close')}
              style={styles.close}
            />
          </View>

          <View style={styles.heading}>
            <AppLogo size={LOGO_SIZE} />
            <Text variant="headlineSmall" style={styles.title} accessibilityRole="header">
              {title}
            </Text>
            <Text variant="bodyMedium" style={styles.subtitle}>
              {subtitle}
            </Text>
          </View>

          <Surface
            elevation={2}
            style={[styles.card, { backgroundColor: theme.colors.surface, borderRadius: theme.custom.radius.card }]}
          >
            {children}
          </Surface>

          {footer && <View style={styles.footer}>{footer}</View>}
        </ScrollView>
      </KeyboardAvoidingView>
    </BrandBackground>
  )
}

const styles = StyleSheet.create({
  fill: {
    flex: 1,
  },
  scroll: {
    flexGrow: 1,
    width: '100%',
    maxWidth: 480,
    alignSelf: 'center',
  },
  topBar: {
    alignItems: 'flex-end',
  },
  close: {
    margin: 0,
  },
  heading: {
    alignItems: 'center',
    gap: 8,
    marginTop: 8,
    marginBottom: 24,
  },
  title: {
    color: colors.common.white,
    fontWeight: '800',
    textAlign: 'center',
    marginTop: 8,
  },
  subtitle: {
    color: colors.common.white,
    opacity: 0.85,
    textAlign: 'center',
    maxWidth: 320,
  },
  card: {
    gap: 14,
    padding: 20,
  },
  footer: {
    alignItems: 'center',
    marginTop: 20,
  },
})
