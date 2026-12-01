// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { router, useLocalSearchParams } from 'expo-router'
import { useState } from 'react'
import { RefreshControl, ScrollView, StyleSheet, View } from 'react-native'
import { Button, IconButton, Text } from 'react-native-paper'
import { useSafeAreaInsets } from 'react-native-safe-area-context'
import { useTranslation } from 'react-i18next'

import { venueDetailsHref } from '@/features/venues/model/venueDetails'
import { DetailRow } from '@/shared/components/DetailRow'
import { EmptyState } from '@/shared/components/EmptyState'
import { ErrorState } from '@/shared/components/ErrorState'
import { LoadingState } from '@/shared/components/LoadingState'
import { OfflineBanner } from '@/shared/components/OfflineBanner'
import { ScreenHeader } from '@/shared/components/ScreenHeader'
import { useDirections } from '@/shared/hooks/useDirections'
import { useDistanceFromDevice } from '@/shared/hooks/useDistanceFromDevice'
import { useIsOnline } from '@/shared/hooks/useIsOnline'
import { useAppTheme } from '@/shared/theme'
import { formatDistance, formatIsoDate, formatTime, joinAddress } from '@/shared/utils/formatters'
import { goBack } from '@/shared/utils/navigation'

import { FixtureHero } from '../components/FixtureHero'
import { FixtureStatusChip } from '../components/FixtureStatusChip'
import { type FixtureDetails } from '../model/fixtureDetails'
import { useFixtureDetails } from '../model/useFixtureDetails'

// No ViewModel: the screen only renders one query.
export function FixtureDetailsScreen() {
  const { fixtureId } = useLocalSearchParams<{ fixtureId: string }>()
  const { t } = useTranslation()
  const theme = useAppTheme()
  const details = useFixtureDetails(fixtureId)

  if (!details.fixture) {
    const renderState = () => {
      if (details.isNotFound) {
        return (
          <EmptyState
            icon="calendar-question"
            title={t('fixtures.details.notFoundTitle')}
            message={t('fixtures.details.notFoundBody')}
            actionLabel={t('common.actions.back')}
            onAction={goBack}
          />
        )
      }

      return details.loadError ? (
        <ErrorState error={details.loadError} onRetry={details.retry} isRetrying={details.isRetrying} />
      ) : (
        <LoadingState />
      )
    }

    return (
      <View style={[styles.screen, { backgroundColor: theme.colors.background }]}>
        <ScreenHeader title={t('fixtures.details.title')} onBack={goBack} />
        {renderState()}
      </View>
    )
  }

  return (
    <FixtureDetailsContent fixture={details.fixture} isRefreshing={details.isRefetching} onRefresh={details.refresh} />
  )
}

interface FixtureDetailsContentProps {
  fixture: FixtureDetails
  isRefreshing: boolean
  onRefresh: () => void
}

function FixtureDetailsContent({ fixture, isRefreshing, onRefresh }: FixtureDetailsContentProps) {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const insets = useSafeAreaInsets()
  const isOnline = useIsOnline()
  // The offline banner covers the top of the photo, so the back button moves under it.
  const [bannerHeight, setBannerHeight] = useState(0)
  // Until the banner is measured, the status bar inset keeps the button where it was.
  const backTop = (isOnline || bannerHeight === 0 ? insets.top : bannerHeight) + 8
  const { venue } = fixture
  const distanceKm = useDistanceFromDevice(venue?.coordinates ?? null)
  const directions = useDirections()
  const gutter = { paddingLeft: insets.left + 16, paddingRight: insets.right + 16 }

  const competition: { label: string; value: string }[] = [
    { label: t('fixtures.details.league'), value: fixture.leagueName },
    { label: t('fixtures.details.season'), value: fixture.seasonName },
    { label: t('fixtures.details.sport'), value: fixture.sportName },
  ].flatMap(({ label, value }) => (value === null ? [] : [{ label, value }]))

  const navigate = () => {
    if (venue) {
      directions.open({
        label: venue.name,
        coordinates: venue.coordinates,
        address: joinAddress(venue.street, venue.city, venue.country),
      })
    }
  }

  return (
    <View style={[styles.screen, { backgroundColor: theme.colors.background }]}>
      <ScrollView
        contentContainerStyle={styles.scroll}
        refreshControl={<RefreshControl refreshing={isRefreshing} onRefresh={onRefresh} />}
      >
        <FixtureHero sportName={fixture.sportName} />

        <View style={[styles.content, gutter]}>
          <View style={styles.tags}>
            {fixture.leagueName && <Tag label={fixture.leagueName} />}
            {fixture.seasonName && <Tag label={fixture.seasonName} />}
            <FixtureStatusChip status={fixture.status} />
          </View>

          <Text variant="headlineSmall" style={styles.title} accessibilityRole="header">
            {fixture.name}
          </Text>

          <View style={styles.rows}>
            <DetailRow
              icon="calendar-month-outline"
              label={t('fixtures.details.date')}
              value={formatIsoDate(fixture.startDate)}
            />
            <DetailRow
              icon="clock-outline"
              label={t('fixtures.details.startTime')}
              value={formatTime(fixture.startDate)}
            />
            {venue && (
              <DetailRow
                icon="map-marker-outline"
                label={t('fixtures.details.location')}
                value={distanceKm === null ? venue.name : `${venue.name} · ${formatDistance(distanceKm)}`}
                onPress={() => router.push(venueDetailsHref(venue.id))}
                accessibilityHint={t('fixtures.details.openVenue')}
              />
            )}
          </View>

          {(fixture.leagueName || fixture.seasonName) && (
            <View
              style={[
                styles.card,
                {
                  backgroundColor: theme.colors.surface,
                  borderColor: theme.colors.outlineVariant,
                  borderRadius: theme.custom.radius.card,
                },
              ]}
            >
              <Text variant="labelMedium" style={[styles.cardTitle, { color: theme.colors.onSurfaceVariant }]}>
                {t('fixtures.details.competition').toUpperCase()}
              </Text>
              <View style={styles.cardItems}>
                {competition.map(({ label, value }) => (
                  <View key={label} style={styles.cardItem}>
                    <Text variant="labelSmall" style={{ color: theme.colors.onSurfaceVariant }}>
                      {label}
                    </Text>
                    <Text variant="bodyMedium" style={styles.cardValue}>
                      {value}
                    </Text>
                  </View>
                ))}
              </View>
            </View>
          )}
        </View>
      </ScrollView>

      {/* At the top like under the header of the other screens; this one has the photo there instead. */}
      <OfflineBanner
        hasData
        style={[styles.offlineBanner, { paddingTop: insets.top + 6 }]}
        onLayout={(event) => setBannerHeight(event.nativeEvent.layout.height)}
      />

      {/* Outside the scroll view, so it stays reachable however far the details are scrolled. */}
      <IconButton
        icon="arrow-left"
        mode="contained"
        onPress={goBack}
        accessibilityLabel={t('common.actions.back')}
        containerColor={theme.colors.surface}
        iconColor={theme.colors.onSurface}
        style={[styles.back, { top: backTop, left: insets.left + 8 }]}
      />

      <View
        style={[
          styles.bottomBar,
          gutter,
          {
            paddingBottom: insets.bottom + 12,
            backgroundColor: theme.colors.background,
            borderTopColor: theme.colors.outlineVariant,
          },
        ]}
      >
        <Button mode="contained" icon="navigation-variant-outline" onPress={navigate} disabled={!venue}>
          {t('common.actions.navigate')}
        </Button>
      </View>
    </View>
  )
}

function Tag({ label }: { label: string }) {
  const theme = useAppTheme()

  return (
    <View
      style={[styles.tag, { backgroundColor: theme.colors.secondaryContainer, borderRadius: theme.custom.radius.pill }]}
    >
      <Text variant="labelMedium" numberOfLines={1} style={{ color: theme.colors.onSecondaryContainer }}>
        {label}
      </Text>
    </View>
  )
}

const styles = StyleSheet.create({
  screen: {
    flex: 1,
  },
  scroll: {
    paddingBottom: 24,
  },
  offlineBanner: {
    position: 'absolute',
    top: 0,
    left: 0,
    right: 0,
  },
  back: {
    position: 'absolute',
    margin: 0,
    opacity: 0.92,
  },
  content: {
    paddingTop: 16,
  },
  tags: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 6,
    marginBottom: 12,
  },
  tag: {
    maxWidth: '100%',
    paddingHorizontal: 10,
    paddingVertical: 3,
  },
  title: {
    fontWeight: '800',
    letterSpacing: -0.6,
  },
  rows: {
    marginTop: 12,
  },
  card: {
    marginTop: 16,
    padding: 16,
    borderWidth: StyleSheet.hairlineWidth,
  },
  cardTitle: {
    marginBottom: 12,
    fontWeight: '700',
    letterSpacing: 0.8,
  },
  cardItems: {
    flexDirection: 'row',
    gap: 8,
  },
  cardItem: {
    flex: 1,
    minWidth: 0,
  },
  cardValue: {
    fontWeight: '700',
  },
  bottomBar: {
    paddingTop: 12,
    borderTopWidth: StyleSheet.hairlineWidth,
  },
})
