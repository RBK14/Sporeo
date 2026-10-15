import { useState } from 'react'
import { StyleSheet, View } from 'react-native'
import { Badge, IconButton, Searchbar } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { ScreenHeader } from '@/shared/components/ScreenHeader'
import { useAppTheme } from '@/shared/theme'

import { type FixtureFiltersState } from '../model/useFixtureFilters'

import { FixtureFiltersPanel } from './FixtureFiltersPanel'

interface FixturesHeaderProps {
  filtersState: FixtureFiltersState
  // Shows the "my location" action inside the search bar.
  onLocate?: () => void
}

const CONTROL_HEIGHT = 44

// Shared header of the map and the list: the app header with the search bar and the filters toggle.
export function FixturesHeader({ filtersState, onLocate }: FixturesHeaderProps) {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const [isFiltersOpen, setIsFiltersOpen] = useState(false)
  // Mock for now – location suggestions are not implemented yet.
  const [searchQuery, setSearchQuery] = useState('')
  const isFilterHighlighted = isFiltersOpen || filtersState.hasActiveFilters

  return (
    <ScreenHeader title={t('fixtures.title')}>
      <View style={styles.row}>
        <Searchbar
          value={searchQuery}
          onChangeText={setSearchQuery}
          placeholder={t('fixtures.search.placeholder')}
          traileringIcon={onLocate ? 'crosshairs-gps' : undefined}
          traileringIconColor={theme.colors.primary}
          onTraileringIconPress={onLocate}
          traileringIconAccessibilityLabel={t('fixtures.map.myLocation')}
          style={[
            styles.searchbar,
            { backgroundColor: theme.colors.surface, borderColor: theme.colors.outlineVariant },
          ]}
          inputStyle={styles.searchInput}
        />

        <View>
          <IconButton
            icon="tune-variant"
            mode="outlined"
            // Brand tint when open or filtering, as in the design.
            containerColor={isFilterHighlighted ? theme.colors.primaryContainer : theme.colors.surface}
            iconColor={isFilterHighlighted ? theme.colors.primary : theme.colors.onSurface}
            onPress={() => setIsFiltersOpen((open) => !open)}
            accessibilityLabel={t('fixtures.filters.open')}
            accessibilityState={{ expanded: isFiltersOpen }}
            style={[styles.filtersButton, { borderColor: theme.colors.outlineVariant }]}
          />
          <Badge visible={filtersState.hasActiveFilters} size={10} style={styles.badge} />
        </View>
      </View>

      {isFiltersOpen && <FixtureFiltersPanel filtersState={filtersState} />}
    </ScreenHeader>
  )
}

const styles = StyleSheet.create({
  row: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
  },
  searchbar: {
    flex: 1,
    height: CONTROL_HEIGHT,
    borderWidth: 1,
  },
  // The Paper input defaults to a 56dp min height.
  searchInput: {
    minHeight: 0,
  },
  filtersButton: {
    width: CONTROL_HEIGHT,
    height: CONTROL_HEIGHT,
    margin: 0,
  },
  badge: {
    position: 'absolute',
    top: 0,
    right: 0,
  },
})
