// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { StyleSheet } from 'react-native'
import { Button } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { useAppTheme } from '@/shared/theme'

import { type FixturesView } from '../model/useFixtureFilters'

interface FixturesViewToggleProps {
  // The view currently shown – the button offers the other one.
  view: FixturesView
  onSwitch: (next: FixturesView) => void
}

// Floating pill at the bottom of the map and the list that switches between them.
export function FixturesViewToggle({ view, onSwitch }: FixturesViewToggleProps) {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const next: FixturesView = view === 'map' ? 'list' : 'map'

  return (
    <Button
      mode="elevated"
      icon={next === 'list' ? 'format-list-bulleted' : 'map-outline'}
      onPress={() => onSwitch(next)}
      buttonColor={theme.colors.surface}
      style={styles.toggle}
    >
      {t(next === 'list' ? 'fixtures.view.list' : 'fixtures.view.map')}
    </Button>
  )
}

const styles = StyleSheet.create({
  toggle: {
    position: 'absolute',
    bottom: 16,
    alignSelf: 'center',
  },
})
