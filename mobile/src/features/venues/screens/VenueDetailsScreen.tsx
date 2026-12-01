// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useLocalSearchParams } from 'expo-router'
import { RefreshControl, ScrollView, StyleSheet, View } from 'react-native'
import { Button, Text } from 'react-native-paper'
import { useSafeAreaInsets } from 'react-native-safe-area-context'
import { useTranslation } from 'react-i18next'

import { EmptyState } from '@/shared/components/EmptyState'
import { ErrorState } from '@/shared/components/ErrorState'
import { LoadingState } from '@/shared/components/LoadingState'
import { OfflineBanner } from '@/shared/components/OfflineBanner'
import { ScreenHeader } from '@/shared/components/ScreenHeader'
import { useDirections } from '@/shared/hooks/useDirections'
import { useDistanceFromDevice } from '@/shared/hooks/useDistanceFromDevice'
import { useAppTheme } from '@/shared/theme'
import { formatDistance, joinAddress } from '@/shared/utils/formatters'
import { goBack } from '@/shared/utils/navigation'

import { VenueImage } from '../components/VenueImage'
import { VenueMap } from '../components/VenueMap'
import { formatLocality, type VenueDetails } from '../model/venueDetails'
import { useVenueDetails } from '../model/useVenueDetails'

// No ViewModel: the screen only renders one query.
export function VenueDetailsScreen() {
  const { venueId } = useLocalSearchParams<{ venueId: string }>()
  const { t } = useTranslation()
  const theme = useAppTheme()
  const details = useVenueDetails(venueId)
  const { venue } = details

  const renderContent = () => {
    if (venue) {
      return <VenueDetailsContent venue={venue} isRefreshing={details.isRefetching} onRefresh={details.refresh} />
    }

    if (details.isNotFound) {
      return (
        <EmptyState
          icon="map-marker-question-outline"
          title={t('venues.notFoundTitle')}
          message={t('venues.notFoundBody')}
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
      <ScreenHeader
        title={venue?.name ?? t('venues.title')}
        subtitle={venue ? formatLocality(venue) || undefined : undefined}
        onBack={goBack}
      />
      <OfflineBanner hasData={venue !== undefined} />
      {renderContent()}
    </View>
  )
}

interface VenueDetailsContentProps {
  venue: VenueDetails
  isRefreshing: boolean
  onRefresh: () => void
}

function VenueDetailsContent({ venue, isRefreshing, onRefresh }: VenueDetailsContentProps) {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const insets = useSafeAreaInsets()
  const distanceKm = useDistanceFromDevice(venue.coordinates)
  const locality = formatLocality(venue)
  const blockStyle = { borderRadius: theme.custom.radius.card }
  const directions = useDirections()

  const navigate = () =>
    directions.open({
      label: venue.name,
      coordinates: venue.coordinates,
      address: joinAddress(venue.street, locality),
    })

  return (
    <ScrollView
      contentContainerStyle={[
        styles.content,
        { paddingLeft: insets.left + 16, paddingRight: insets.right + 16, paddingBottom: insets.bottom + 24 },
      ]}
      refreshControl={<RefreshControl refreshing={isRefreshing} onRefresh={onRefresh} />}
    >
      <VenueImage style={[styles.image, blockStyle]} />

      {venue.coordinates && <VenueMap coordinates={venue.coordinates} onPress={navigate} />}

      <View
        style={[
          styles.card,
          blockStyle,
          { backgroundColor: theme.colors.surface, borderColor: theme.colors.outlineVariant },
        ]}
      >
        <View style={styles.address}>
          <Text variant="labelSmall" style={{ color: theme.colors.onSurfaceVariant }}>
            {t('venues.address')}
          </Text>
          <Text variant="bodyMedium" style={styles.street}>
            {venue.street ?? venue.name}
          </Text>
          {locality ? (
            <Text variant="bodySmall" style={{ color: theme.colors.onSurfaceVariant }}>
              {locality}
            </Text>
          ) : null}
        </View>

        {distanceKm !== null && (
          <View style={styles.distance}>
            <Text variant="labelSmall" style={{ color: theme.colors.onSurfaceVariant }}>
              {t('venues.distance')}
            </Text>
            <Text variant="titleLarge" style={[styles.distanceValue, { color: theme.colors.primary }]}>
              {formatDistance(distanceKm)}
            </Text>
          </View>
        )}
      </View>

      <Button mode="contained" icon="navigation-variant-outline" onPress={navigate}>
        {t('common.actions.navigate')}
      </Button>
    </ScrollView>
  )
}

const styles = StyleSheet.create({
  screen: {
    flex: 1,
  },
  content: {
    gap: 12,
    paddingTop: 16,
  },
  image: {
    height: 180,
  },
  card: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 16,
    padding: 16,
    borderWidth: StyleSheet.hairlineWidth,
  },
  address: {
    flex: 1,
    minWidth: 0,
    gap: 2,
  },
  street: {
    fontWeight: '600',
  },
  distance: {
    alignItems: 'flex-end',
  },
  distanceValue: {
    fontWeight: '800',
    letterSpacing: -0.4,
  },
})
