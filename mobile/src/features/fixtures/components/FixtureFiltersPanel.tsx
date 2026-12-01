// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { StyleSheet, View } from 'react-native'
import { Button } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { ChipSelect } from '@/shared/components/ChipSelect'
import { DateField } from '@/shared/components/DateField'
import { FieldLabel } from '@/shared/components/FieldLabel'
import { SliderField } from '@/shared/components/SliderField'
import { formatDistance } from '@/shared/utils/formatters'

import {
  fromDateKey,
  MAX_RADIUS_KM,
  MIN_RADIUS_KM,
  RADIUS_STEP_KM,
  toDateKey,
  todayKey,
} from '../model/fixtureFilters'
import { type FixtureFiltersState } from '../model/useFixtureFilters'
import { useFixtureFilterOptions } from '../model/useFixtureFilterOptions'

interface FixtureFiltersPanelProps {
  filtersState: FixtureFiltersState
}

// Filters supported by GET /fixtures/nearby: sport, league, date range and search radius.
export function FixtureFiltersPanel({ filtersState }: FixtureFiltersPanelProps) {
  const { t } = useTranslation()
  const { filters, changeFilters, changeSport, clearFilters, hasActiveFilters } = filtersState
  const { sportOptions, leagueOptions } = useFixtureFilterOptions(filters.sportId)

  const today = todayKey()
  const dateFrom = fromDateKey(filters.dateFrom)
  const dateTo = filters.dateTo ? fromDateKey(filters.dateTo) : null

  return (
    <View style={styles.panel}>
      <View style={styles.section}>
        <FieldLabel>{t('fixtures.filters.sport')}</FieldLabel>
        <ChipSelect
          options={sportOptions}
          value={filters.sportId}
          onChange={changeSport}
          allLabel={t('fixtures.filters.all')}
        />
      </View>

      {filters.sportId && leagueOptions.length > 0 && (
        <View style={styles.section}>
          <FieldLabel>{t('fixtures.filters.league')}</FieldLabel>
          <ChipSelect
            options={leagueOptions}
            value={filters.leagueId}
            onChange={(leagueId) => changeFilters({ leagueId })}
            allLabel={t('fixtures.filters.allLeagues')}
          />
        </View>
      )}

      <View style={styles.section}>
        <FieldLabel>{t('fixtures.filters.dates')}</FieldLabel>
        <View style={styles.dates}>
          <DateField
            label={t('fixtures.filters.dateFrom')}
            value={dateFrom}
            minimumDate={fromDateKey(today) ?? undefined}
            maximumDate={dateTo ?? undefined}
            // Clearing goes back to today – past events are never listed.
            onChange={(date) => changeFilters({ dateFrom: date ? toDateKey(date) : today })}
            clearable={filters.dateFrom !== today}
            clearLabel={t('fixtures.filters.clearDate')}
          />
          <DateField
            label={t('fixtures.filters.dateTo')}
            value={dateTo}
            minimumDate={dateFrom ?? undefined}
            onChange={(date) => changeFilters({ dateTo: date ? toDateKey(date) : null })}
            clearLabel={t('fixtures.filters.clearDate')}
          />
        </View>
      </View>

      <SliderField
        label={t('fixtures.filters.radius')}
        value={filters.radiusKm}
        minimumValue={MIN_RADIUS_KM}
        maximumValue={MAX_RADIUS_KM}
        step={RADIUS_STEP_KM}
        formatValue={formatDistance}
        onChange={(radiusKm) => changeFilters({ radiusKm })}
      />

      {hasActiveFilters && (
        <Button mode="text" icon="filter-remove-outline" onPress={clearFilters} style={styles.clear} compact>
          {t('fixtures.filters.clear')}
        </Button>
      )}
    </View>
  )
}

const styles = StyleSheet.create({
  panel: {
    gap: 18,
    paddingTop: 16,
    paddingBottom: 4,
  },
  section: {
    gap: 8,
  },
  dates: {
    flexDirection: 'row',
    gap: 8,
  },
  clear: {
    alignSelf: 'flex-start',
  },
})
