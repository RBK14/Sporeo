import { useState } from 'react'
import { StyleSheet, View } from 'react-native'
import { Badge, IconButton, Searchbar, SegmentedButtons, Text } from 'react-native-paper'
import { useSafeAreaInsets } from 'react-native-safe-area-context'
import { useTranslation } from 'react-i18next'

import { useAppTheme } from '@/shared/theme'

import { type FixturesView, type FixtureFiltersState } from '../model/useFixtureFilters'

import { FixtureFiltersPanel } from './FixtureFiltersPanel'

interface FixturesHeaderProps {
  view: FixturesView
  filtersState: FixtureFiltersState
  // Shows the "my location" action inside the search bar.
  onLocate?: () => void
}

const CONTROL_HEIGHT = 44

// Shared header of the map and the list: title with the view switch, the search bar and the filters toggle.
export function FixturesHeader({ view, filtersState, onLocate }: FixturesHeaderProps) {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const insets = useSafeAreaInsets()
  const [isFiltersOpen, setIsFiltersOpen] = useState(false)
  // Mock for now – location suggestions are not implemented yet.
  const [searchQuery, setSearchQuery] = useState('')
  const isFilterHighlighted = isFiltersOpen || filtersState.hasActiveFilters

  return (
    <View
      style={[
        styles.header,
        {
          paddingTop: insets.top + 8,
          paddingLeft: insets.left + 16,
          paddingRight: insets.right + 16,
          backgroundColor: theme.colors.background,
          borderBottomColor: theme.colors.outlineVariant,
        },
      ]}
    >
      <View style={styles.row}>
        <Text variant="titleLarge" numberOfLines={1} style={styles.title} accessibilityRole="header">
          {t('fixtures.title')}
        </Text>

        <SegmentedButtons
          value={view}
          onValueChange={(next) => {
            if (next !== view) {
              filtersState.switchView(next)
            }
          }}
          density="small"
          buttons={[
            { value: 'map', icon: 'map-outline', accessibilityLabel: t('fixtures.view.map'), style: styles.viewButton },
            {
              value: 'list',
              icon: 'format-list-bulleted',
              accessibilityLabel: t('fixtures.view.list'),
              style: styles.viewButton,
            },
          ]}
          style={styles.viewSwitch}
        />
      </View>

      <View style={styles.row}>
        <Searchbar
          value={searchQuery}
          onChangeText={setSearchQuery}
          placeholder={t('fixtures.search.placeholder')}
          traileringIcon={onLocate ? 'crosshairs-gps' : undefined}
          traileringIconColor={theme.colors.primary}
          onTraileringIconPress={onLocate}
          traileringIconAccessibilityLabel={t('fixtures.map.myLocation')}
          style={[styles.searchbar, { backgroundColor: theme.colors.surface, borderColor: theme.colors.outlineVariant }]}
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
    </View>
  )
}

const styles = StyleSheet.create({
  header: {
    gap: 10,
    paddingBottom: 12,
    borderBottomWidth: StyleSheet.hairlineWidth,
  },
  title: {
    flex: 1,
    fontWeight: '800',
  },
  row: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
  },
  viewSwitch: {
    width: 112,
  },
  // Icon-only segments – drop Paper's 76dp minimum meant for labels.
  viewButton: {
    minWidth: 0,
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
