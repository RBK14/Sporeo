// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ReactNode, useState } from 'react'
import { StyleSheet, View } from 'react-native'
import { Badge, IconButton, Searchbar } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { LocationSearchResults } from '@/features/locations/components/LocationSearchResults'
import { type SelectedPlace, useLocationSearch } from '@/features/locations/model/useLocationSearch'
import { ScreenHeader } from '@/shared/components/ScreenHeader'
import { useAppTheme } from '@/shared/theme'

import { type FixtureFiltersState } from '../model/useFixtureFilters'

import { FixtureFiltersPanel } from './FixtureFiltersPanel'

interface FixturesHeaderProps {
  filtersState: FixtureFiltersState
  // Shows the "my location" action inside the search bar.
  onLocate?: () => void
  // A place picked in the location search.
  onSelectPlace: (place: SelectedPlace) => void
  // The screen content under the header; the open search covers it.
  children: ReactNode
}

const CONTROL_HEIGHT = 44

// Shared frame of the map and the list: the app header with the search bar and the filters toggle,
// and the screen content under it.
export function FixturesHeader({ filtersState, onLocate, onSelectPlace, children }: FixturesHeaderProps) {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const [isFiltersOpen, setIsFiltersOpen] = useState(false)
  const search = useLocationSearch({ onSelect: onSelectPlace })
  const isFilterHighlighted = isFiltersOpen || filtersState.hasActiveFilters

  // The search results and the filters share the space under the row – one at a time.
  const openSearch = () => {
    setIsFiltersOpen(false)
    search.open()
  }

  const toggleFilters = () => {
    if (search.isOpen) {
      search.close()
    }

    setIsFiltersOpen((open) => !open)
  }

  return (
    <View style={styles.screen}>
      <ScreenHeader title={t('fixtures.title')}>
        <View style={styles.row}>
          <Searchbar
            // Closed, the bar only says a place is selected – the Google name is not shown outside the panel.
            // Open, it starts empty with the recent locations.
            value={search.isOpen ? search.query : filtersState.origin ? t('fixtures.search.selectedLocation') : ''}
            onChangeText={search.changeQuery}
            // Open, the clear icon only empties the text (Paper calls onChangeText). Closed, it clears
            // the shown place and goes back to searching around the device.
            onClearIconPress={search.isOpen ? undefined : onLocate}
            clearAccessibilityLabel={search.isOpen ? t('fixtures.search.clear') : t('fixtures.map.myLocation')}
            onFocus={openSearch}
            placeholder={t('fixtures.search.placeholder')}
            icon={search.isOpen ? 'arrow-left' : 'magnify'}
            onIconPress={search.isOpen ? search.close : openSearch}
            iconColor={theme.colors.onSurfaceVariant}
            searchAccessibilityLabel={search.isOpen ? t('fixtures.search.close') : undefined}
            traileringIcon={onLocate && !search.isOpen ? 'crosshairs-gps' : undefined}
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
              onPress={toggleFilters}
              accessibilityLabel={t('fixtures.filters.open')}
              accessibilityState={{ expanded: isFiltersOpen }}
              style={[styles.filtersButton, { borderColor: theme.colors.outlineVariant }]}
            />
            <Badge visible={filtersState.hasActiveFilters} size={10} style={styles.badge} />
          </View>
        </View>

        {isFiltersOpen && <FixtureFiltersPanel filtersState={filtersState} />}
      </ScreenHeader>

      {/* The map stays mounted (a remount loses the camera); the open search is laid over it. */}
      <View style={styles.content}>
        {children}
        {search.isOpen && <LocationSearchResults search={search} />}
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
  },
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
