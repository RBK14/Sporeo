// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { router } from 'expo-router'
import { memo } from 'react'
import {
  type LayoutChangeEvent,
  Platform,
  Pressable,
  type StyleProp,
  StyleSheet,
  View,
  type ViewStyle,
} from 'react-native'
import { Icon, Text } from 'react-native-paper'

import { useAppTheme } from '@/shared/theme'
import { formatDistance, formatEventDateTime } from '@/shared/utils/formatters'

import { fixtureDetailsHref } from '../model/fixtureDetails'
import { type NearbyFixture } from '../model/nearbyFixture'

import { FixtureImage } from './FixtureImage'

const IMAGE_SIZE = 96

interface FixtureCardProps {
  fixture: NearbyFixture
  style?: StyleProp<ViewStyle>
  onLayout?: (event: LayoutChangeEvent) => void
}

// Photo on the left; sport and league, name, venue and date on the right, distance in the bottom-right corner.
// Tapping it opens the fixture details.
export const FixtureCard = memo(function FixtureCard({ fixture, style, onLayout }: FixtureCardProps) {
  const theme = useAppTheme()
  const details = [fixture.sportName, fixture.leagueName].filter(Boolean).join(' · ')
  const venue = [fixture.venueName, fixture.venueCity].filter(Boolean).join(', ')

  return (
    <Pressable
      onLayout={onLayout}
      onPress={() => router.push(fixtureDetailsHref(fixture.id))}
      accessibilityRole="button"
      android_ripple={{ color: theme.colors.surfaceVariant }}
      style={({ pressed }) => [
        styles.card,
        {
          // Android shows the ripple – a pressed background there would hide it.
          backgroundColor: pressed && Platform.OS !== 'android' ? theme.colors.surfaceVariant : theme.colors.surface,
          borderColor: theme.colors.outlineVariant,
          borderRadius: theme.custom.radius.card,
        },
        style,
      ]}
    >
      <FixtureImage sportName={fixture.sportName} style={[styles.image, { borderRadius: theme.custom.radius.block }]} />

      <View style={styles.info}>
        <Text variant="labelMedium" numberOfLines={1} style={{ color: theme.colors.onSurfaceVariant }}>
          {details}
        </Text>
        <Text variant="titleSmall" numberOfLines={2} style={styles.name}>
          {fixture.name}
        </Text>
        <MetaRow icon="map-marker-outline" text={venue} />
        <View style={styles.bottomRow}>
          <View style={styles.date}>
            <MetaRow icon="calendar-blank-outline" text={formatEventDateTime(fixture.startDate)} />
          </View>
          <Text variant="bodySmall" style={styles.distance}>
            {formatDistance(fixture.distanceKm)}
          </Text>
        </View>
      </View>
    </Pressable>
  )
})

function MetaRow({ icon, text }: { icon: string; text: string }) {
  const theme = useAppTheme()

  return (
    <View style={styles.meta}>
      <Icon source={icon} size={14} color={theme.colors.onSurfaceVariant} />
      <Text variant="bodySmall" numberOfLines={1} style={[styles.metaText, { color: theme.colors.onSurfaceVariant }]}>
        {text}
      </Text>
    </View>
  )
}

const styles = StyleSheet.create({
  card: {
    flexDirection: 'row',
    gap: 12,
    padding: 12,
    borderWidth: StyleSheet.hairlineWidth,
    // Keeps the Android ripple inside the rounded corners.
    overflow: 'hidden',
  },
  image: {
    width: IMAGE_SIZE,
    height: IMAGE_SIZE,
  },
  info: {
    flex: 1,
    minWidth: 0,
    gap: 4,
    justifyContent: 'center',
  },
  name: {
    fontWeight: '700',
  },
  // The date takes the free space, the distance sits at the right edge.
  bottomRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
  },
  date: {
    flex: 1,
    minWidth: 0,
  },
  distance: {
    flexShrink: 0,
    fontWeight: '700',
  },
  meta: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 4,
  },
  metaText: {
    flex: 1,
  },
})
