import { FlatList, StyleSheet, View } from 'react-native'
import { ActivityIndicator } from 'react-native-paper'
import { useSafeAreaInsets } from 'react-native-safe-area-context'
import { useTranslation } from 'react-i18next'

import { EmptyState } from '@/shared/components/EmptyState'
import { ErrorState } from '@/shared/components/ErrorState'
import { LoadingState } from '@/shared/components/LoadingState'
import { LocationPermissionGate } from '@/shared/components/LocationPermissionGate'
import { type Coordinates } from '@/shared/hooks/useDeviceLocation'

import { FixtureCard } from '../components/FixtureCard'
import { FixturesHeader } from '../components/FixturesHeader'
import { toNearbyFixturesParams } from '../model/toNearbyFixturesParams'
import { useFixtureFilters } from '../model/useFixtureFilters'
import { useNearbyFixtures } from '../model/useNearbyFixtures'

export function FixturesListScreen() {
  return (
    <LocationPermissionGate>{(position) => <FixturesListContent devicePosition={position} />}</LocationPermissionGate>
  )
}

// No ViewModel: the screen only reads the filters and pages through one query.
function FixturesListContent({ devicePosition }: { devicePosition: Coordinates }) {
  const { t } = useTranslation()
  const insets = useSafeAreaInsets()
  const filtersState = useFixtureFilters()
  const origin = filtersState.origin ?? devicePosition
  const {
    data,
    isPending,
    isError,
    isRefetching,
    isPlaceholderData,
    refetch,
    hasNextPage,
    isFetchingNextPage,
    fetchNextPage,
  } = useNearbyFixtures(toNearbyFixturesParams(filtersState.filters, origin))

  const renderContent = () => {
    if (isPending) {
      return <LoadingState />
    }

    if (isError) {
      return <ErrorState onRetry={() => void refetch()} />
    }

    return (
      <FlatList
        data={data.fixtures}
        keyExtractor={(fixture) => fixture.id}
        renderItem={({ item }) => <FixtureCard fixture={item} />}
        contentContainerStyle={[
          styles.content,
          { paddingBottom: insets.bottom + 16 },
          data.fixtures.length === 0 && styles.emptyContent,
        ]}
        ListEmptyComponent={
          <EmptyState
            title={t('fixtures.empty.title')}
            message={t('fixtures.empty.body')}
            actionLabel={filtersState.hasActiveFilters ? t('fixtures.filters.clear') : undefined}
            onAction={filtersState.clearFilters}
          />
        }
        ListFooterComponent={isFetchingNextPage ? <ActivityIndicator style={styles.footer} /> : null}
        onEndReached={() => {
          // Placeholder pages belong to the previous filters – never page through them.
          if (hasNextPage && !isFetchingNextPage && !isPlaceholderData) {
            void fetchNextPage()
          }
        }}
        onEndReachedThreshold={0.5}
        refreshing={isRefetching && !isFetchingNextPage && !isPlaceholderData}
        onRefresh={() => void refetch()}
      />
    )
  }

  return (
    <View style={styles.screen}>
      <FixturesHeader view="list" filtersState={filtersState} />
      {renderContent()}
    </View>
  )
}

const styles = StyleSheet.create({
  screen: {
    flex: 1,
  },
  content: {
    gap: 10,
    paddingHorizontal: 16,
    paddingTop: 16,
  },
  emptyContent: {
    flexGrow: 1,
  },
  footer: {
    paddingVertical: 16,
  },
})
