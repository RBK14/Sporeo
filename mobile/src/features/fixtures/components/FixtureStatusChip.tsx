// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { StyleSheet, View } from 'react-native'
import { Text } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { type StatusColorKey, useAppTheme } from '@/shared/theme'

import { type FixtureStatus } from '../model/fixtureDetails'

// Finished and unknown fixtures get the neutral look.
const STATUS_TONE: Record<FixtureStatus, StatusColorKey | null> = {
  scheduled: 'info',
  live: 'success',
  postponed: 'warning',
  cancelled: 'error',
  finished: null,
  unknown: null,
}

export function FixtureStatusChip({ status }: { status: FixtureStatus }) {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const tone = STATUS_TONE[status]
  const surface = tone && theme.custom.statusSurface[tone]

  // Same pairing as the error container: light tint with the dark tone, swapped in the dark theme.
  const colors = surface
    ? { backgroundColor: theme.dark ? surface.dark : surface.light, color: theme.dark ? surface.light : surface.dark }
    : { backgroundColor: theme.colors.surfaceVariant, color: theme.colors.onSurfaceVariant }

  return (
    <View style={[styles.chip, { backgroundColor: colors.backgroundColor, borderRadius: theme.custom.radius.pill }]}>
      <Text variant="labelMedium" style={[styles.label, { color: colors.color }]}>
        {t(`fixtures.status.${status}`)}
      </Text>
    </View>
  )
}

const styles = StyleSheet.create({
  chip: {
    paddingHorizontal: 10,
    paddingVertical: 3,
  },
  label: {
    fontWeight: '700',
  },
})
