import { FlatList, StyleSheet } from 'react-native'
import { Divider } from 'react-native-paper'

import { EmptyState } from '@/shared/components/EmptyState'
import { ErrorState } from '@/shared/components/ErrorState'
import { LoadingState } from '@/shared/components/LoadingState'

import { useGetFixtures } from '../api/generated/fixturesApi'
import { FixtureListItem } from '../components/FixtureListItem'

const PAGE_SIZE = 20

export function FixturesScreen() {
  // TODO: Switch to infinite scrolling (hasNextPage) once the list grows past one page.
  const { data, isPending, isError, isRefetching, refetch } = useGetFixtures({ PageNumber: 1, PageSize: PAGE_SIZE })

  if (isPending) {
    return <LoadingState />
  }

  if (isError) {
    return <ErrorState onRetry={() => void refetch()} />
  }

  return (
    <FlatList
      data={data.items}
      keyExtractor={(fixture) => fixture.id}
      renderItem={({ item }) => <FixtureListItem fixture={item} />}
      ItemSeparatorComponent={Divider}
      ListEmptyComponent={EmptyState}
      contentContainerStyle={data.items.length === 0 && styles.emptyContent}
      refreshing={isRefetching}
      onRefresh={() => void refetch()}
    />
  )
}

const styles = StyleSheet.create({
  emptyContent: {
    flexGrow: 1,
  },
})
