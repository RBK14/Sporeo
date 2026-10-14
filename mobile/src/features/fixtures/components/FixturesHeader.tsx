import { useState } from 'react'
import { StyleSheet, View } from 'react-native'
import { Badge, IconButton, SegmentedButtons, Text } from 'react-native-paper'
import { useSafeAreaInsets } from 'react-native-safe-area-context'
import { useTranslation } from 'react-i18next'

import { useAppTheme } from '@/shared/theme'

import { type FixturesView, type FixtureFiltersState } from '../model/useFixtureFilters'

import { FixtureFiltersPanel } from './FixtureFiltersPanel'

interface FixturesHeaderProps {
  view: FixturesView
  filtersState: FixtureFiltersState
}

// Shared header of the map and the list: title, the filters toggle and the view switch.
export function FixturesHeader({ view, filtersState }: FixturesHeaderProps) {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const insets = useSafeAreaInsets()
  const [isFiltersOpen, setIsFiltersOpen] = useState(false)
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
      <Text variant="titleLarge" numberOfLines={1} style={styles.title} accessibilityRole="header">
        {t('fixtures.title')}
      </Text>

      {/* The view switch on the left, the filters toggle on the right. */}
      <View style={styles.controlsRow}>
        <SegmentedButtons
          value={view}
          onValueChange={(next) => {
            if (next !== view) {
              filtersState.switchView(next)
            }
          }}
          density="small"
          buttons={[
            { value: 'map', label: t('fixtures.view.map'), icon: 'map-outline' },
            { value: 'list', label: t('fixtures.view.list'), icon: 'format-list-bulleted' },
          ]}
          style={styles.viewSwitch}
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
    fontWeight: '800',
  },
  controlsRow: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: 8,
  },
  viewSwitch: {
    width: 220,
  },
  filtersButton: {
    margin: 0,
  },
  badge: {
    position: 'absolute',
    top: 0,
    right: 0,
  },
})
