// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Href, router } from 'expo-router'
import { useEffect, useState } from 'react'
import { Animated, Easing, StyleSheet, View } from 'react-native'
import { Button, Icon, Text } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { useAppTheme } from '@/shared/theme'

import { ScreenHeader } from './ScreenHeader'

interface ComingSoonProps {
  title: string
  description: string
  icon: string
  // Set for screens pushed over the tabs.
  onBack?: () => void
}

const RING_SIZE = 120
const TILE_SIZE = 84
// Built as unknown: the generated typed routes do not reliably list the app routes.
const EVENTS_HREF: unknown = '/nearby'

// Placeholder screen of a tab that is not built yet.
export function ComingSoon({ title, description, icon, onBack }: ComingSoonProps) {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const [rotation] = useState(() => new Animated.Value(0))

  // Slowly spinning dashed ring around the icon, as in the design.
  useEffect(() => {
    const spin = Animated.loop(
      Animated.timing(rotation, {
        toValue: 1,
        duration: 18000,
        easing: (progress) => Easing.linear(progress),
        useNativeDriver: true,
      }),
    )
    spin.start()
    return () => spin.stop()
  }, [rotation])

  const rotate = rotation.interpolate({ inputRange: [0, 1], outputRange: ['0deg', '360deg'] })

  return (
    <View style={[styles.screen, { backgroundColor: theme.colors.background }]}>
      <ScreenHeader title={title} onBack={onBack} />

      <View style={styles.content}>
        <View style={styles.art}>
          <Animated.View style={[styles.ring, { borderColor: theme.colors.primary, transform: [{ rotate }] }]} />
          <View style={[styles.tile, { backgroundColor: theme.colors.primaryContainer }]}>
            <Icon source={icon} size={40} color={theme.colors.primary} />
          </View>
        </View>

        <Text variant="labelSmall" style={[styles.badge, { color: theme.colors.primary }]}>
          {t('common.comingSoon.badge').toUpperCase()}
        </Text>
        <Text variant="headlineSmall" style={styles.title}>
          {t('common.comingSoon.title')}
        </Text>
        <Text variant="bodyMedium" style={[styles.description, { color: theme.colors.onSurfaceVariant }]}>
          {description}
        </Text>
        <Button mode="outlined" onPress={() => router.navigate(EVENTS_HREF as Href)}>
          {t('common.comingSoon.backToEvents')}
        </Button>
      </View>
    </View>
  )
}

const styles = StyleSheet.create({
  screen: {
    flex: 1,
  },
  content: {
    flex: 1,
    alignItems: 'center',
    justifyContent: 'center',
    paddingHorizontal: 32,
    paddingBottom: 48,
  },
  art: {
    width: RING_SIZE,
    height: RING_SIZE,
    alignItems: 'center',
    justifyContent: 'center',
    marginBottom: 24,
  },
  ring: {
    ...StyleSheet.absoluteFill,
    borderRadius: RING_SIZE / 2,
    borderWidth: 1.5,
    borderStyle: 'dashed',
    opacity: 0.35,
  },
  tile: {
    width: TILE_SIZE,
    height: TILE_SIZE,
    borderRadius: 28,
    alignItems: 'center',
    justifyContent: 'center',
  },
  badge: {
    fontWeight: '700',
    letterSpacing: 1.6,
  },
  title: {
    fontWeight: '700',
    marginBottom: 8,
    textAlign: 'center',
  },
  description: {
    maxWidth: 280,
    marginBottom: 24,
    lineHeight: 22,
    textAlign: 'center',
  },
})
