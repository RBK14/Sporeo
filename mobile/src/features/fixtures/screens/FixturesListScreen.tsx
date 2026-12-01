// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { FlatList, StyleSheet } from 'react-native'
import { useTranslation } from 'react-i18next'

import { loadErrorOf } from '@/shared/api/loadError'
import { refetchWithFeedback } from '@/shared/api/refetchWithFeedback'
import { EmptyState } from '@/shared/components/EmptyState'
import { ErrorState } from '@/shared/components/ErrorState'
import { LoadingState } from '@/shared/components/LoadingState'
import { LocationPermissionGate } from '@/shared/components/LocationPermissionGate'
import { OfflineBanner } from '@/shared/components/OfflineBanner'
import { type Coordinates } from '@/shared/hooks/useDeviceLocation'

import { FixtureCard } from '../components/FixtureCard'
import { FixturesHeader } from '../components/FixturesHeader'
import { FixturesViewToggle } from '../components/FixturesViewToggle'
import { toNearbyFixturesParams } from '../model/toNearbyFixturesParams'
import { useFixtureFilters } from '../model/useFixtureFilters'
import { useNearbyFixtures } from '../model/useNearbyFixtures'

export function FixturesListScreen() {
  return (
    <LocationPermissionGate>{(position) => <FixturesListContent devicePosition={position} />}</LocationPermissionGate>
  )
}

// No ViewModel: the screen only reads the filters and one query.
function FixturesListContent({ devicePosition }: { devicePosition: Coordinates }) {
  const { t } = useTranslation()
  const filtersState = useFixtureFilters()
  const origin = filtersState.origin ?? devicePosition
  const query = useNearbyFixtures(toNearbyFixturesParams(filtersState.filters, origin))
  const { data, isPending, isFetching, isRefetching, isPlaceholderData, refetch } = query
  // Only an error without loaded data, also offline – a failed refresh keeps the list on screen.
  const loadError = loadErrorOf(query)

  const renderContent = () => {
    if (loadError) {
      return <ErrorState error={loadError} onRetry={() => void refetch()} isRetrying={isFetching} />
    }

    if (isPending || !data) {
      return <LoadingState />
    }

    return (
      <FlatList
        data={data.fixtures}
        keyExtractor={(fixture) => fixture.id}
        renderItem={({ item }) => <FixtureCard fixture={item} />}
        contentContainerStyle={[styles.content, data.fixtures.length === 0 && styles.emptyContent]}
        ListEmptyComponent={
          <EmptyState
            icon="calendar-remove-outline"
            title={t('fixtures.empty.title')}
            message={t('fixtures.empty.body')}
            actionLabel={filtersState.hasActiveFilters ? t('fixtures.filters.clear') : undefined}
            onAction={filtersState.clearFilters}
          />
        }
        refreshing={isRefetching && !isPlaceholderData}
        onRefresh={() => void refetchWithFeedback(refetch)}
      />
    )
  }

  return (
    <FixturesHeader
      filtersState={filtersState}
      onLocate={() => filtersState.setOrigin(null)}
      onSelectPlace={({ coordinates }) => filtersState.setOrigin(coordinates)}
    >
      <OfflineBanner hasData={data !== undefined && !isPlaceholderData} />
      {renderContent()}
      <FixturesViewToggle view="list" onSwitch={filtersState.switchView} />
    </FixturesHeader>
  )
}

const styles = StyleSheet.create({
  content: {
    gap: 10,
    paddingHorizontal: 16,
    paddingTop: 16,
    // Room for the floating view toggle over the last card.
    paddingBottom: 80,
  },
  emptyContent: {
    flexGrow: 1,
  },
})
