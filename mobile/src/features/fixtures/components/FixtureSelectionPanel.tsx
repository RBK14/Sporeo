// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useRef, useState } from 'react'
import { FlatList, LayoutAnimation, Pressable, StyleSheet, View } from 'react-native'
import { IconButton, Text } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { useAppTheme } from '@/shared/theme'

import { type NearbyFixture } from '../model/nearbyFixture'

import { FixtureCard } from './FixtureCard'

const CARD_GAP = 10
// Cards visible at once when the panel is expanded – more than that scroll inside it.
const EXPANDED_CARDS = 2

interface FixtureSelectionPanelProps {
  fixtures: NearbyFixture[]
  onClose: () => void
}

// Shown under the (then smaller) map: one card of the tapped event or cluster,
// expandable to two via the handle when the selection holds more.
export function FixtureSelectionPanel({ fixtures, onClose }: FixtureSelectionPanelProps) {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const [isExpanded, setIsExpanded] = useState(false)
  // Measured from the first card, so the window fits whatever the card renders.
  const [cardHeight, setCardHeight] = useState<number | null>(null)

  const listRef = useRef<FlatList<NearbyFixture>>(null)

  const canExpand = fixtures.length > 1
  const visibleCards = isExpanded ? Math.min(EXPANDED_CARDS, fixtures.length) : 1
  const listHeight = cardHeight === null ? undefined : visibleCards * cardHeight + (visibleCards - 1) * CARD_GAP

  const toggle = () => {
    LayoutAnimation.configureNext(LayoutAnimation.Presets.easeInEaseOut)
    // Collapsing goes back to the first card.
    if (isExpanded) {
      listRef.current?.scrollToOffset({ offset: 0, animated: false })
    }
    setIsExpanded(!isExpanded)
  }

  return (
    <View
      style={[
        styles.panel,
        {
          backgroundColor: theme.colors.background,
          borderTopLeftRadius: theme.custom.radius.card,
          borderTopRightRadius: theme.custom.radius.card,
          shadowColor: theme.colors.shadow,
        },
      ]}
    >
      <Pressable
        onPress={canExpand ? toggle : undefined}
        disabled={!canExpand}
        accessibilityRole="button"
        accessibilityLabel={canExpand ? t(isExpanded ? 'fixtures.map.collapse' : 'fixtures.map.expand') : undefined}
        style={styles.topBar}
      >
        <Text variant="labelLarge" style={[styles.count, { color: theme.colors.onSurfaceVariant }]}>
          {t('fixtures.count', { count: fixtures.length })}
        </Text>
        {/* The handle only means something when there is more to show. */}
        {canExpand && <View style={[styles.handle, { backgroundColor: theme.colors.outlineVariant }]} />}
        <IconButton
          icon="close"
          size={20}
          onPress={onClose}
          accessibilityLabel={t('fixtures.map.close')}
          style={styles.close}
        />
      </Pressable>

      <FlatList
        ref={listRef}
        // Only the first card until it is measured – otherwise every card flashes before the height cap applies.
        data={cardHeight === null ? fixtures.slice(0, 1) : fixtures}
        keyExtractor={(fixture) => fixture.id}
        renderItem={({ item, index }) => (
          <FixtureCard
            fixture={item}
            onLayout={index === 0 ? (event) => setCardHeight(event.nativeEvent.layout.height) : undefined}
          />
        )}
        style={{ height: listHeight }}
        contentContainerStyle={styles.cards}
      />
    </View>
  )
}

const styles = StyleSheet.create({
  panel: {
    // Overlaps the map edge slightly so the rounded corners sit on the map.
    marginTop: -16,
    // The tab bar below owns the bottom safe area.
    paddingBottom: 12,
    elevation: 8,
    shadowOpacity: 0.12,
    shadowRadius: 12,
    shadowOffset: { width: 0, height: -4 },
  },
  topBar: {
    height: 40,
    alignItems: 'center',
    justifyContent: 'center',
  },
  handle: {
    width: 36,
    height: 4,
    borderRadius: 2,
  },
  count: {
    position: 'absolute',
    left: 16,
  },
  close: {
    position: 'absolute',
    right: 8,
    margin: 0,
  },
  cards: {
    gap: CARD_GAP,
    paddingHorizontal: 16,
  },
})
