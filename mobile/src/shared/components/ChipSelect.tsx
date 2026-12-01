// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { ScrollView, StyleSheet } from 'react-native'
import { Chip } from 'react-native-paper'

import { useAppTheme } from '@/shared/theme'

export interface ChipOption {
  value: string
  label: string
}

interface ChipSelectProps {
  options: readonly ChipOption[]
  // null = the "all" chip is selected.
  value: string | null
  onChange: (value: string | null) => void
  allLabel: string
}

// Single choice from a horizontally scrolling row of chips, led by an "all" chip.
export function ChipSelect({ options, value, onChange, allLabel }: ChipSelectProps) {
  return (
    <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={styles.row}>
      <SelectChip label={allLabel} selected={value === null} onPress={() => onChange(null)} />
      {options.map((option) => (
        <SelectChip
          key={option.value}
          label={option.label}
          selected={value === option.value}
          onPress={() => onChange(option.value)}
        />
      ))}
    </ScrollView>
  )
}

interface SelectChipProps {
  label: string
  selected: boolean
  onPress: () => void
}

function SelectChip({ label, selected, onPress }: SelectChipProps) {
  const theme = useAppTheme()

  return (
    <Chip
      mode="outlined"
      selected={selected}
      showSelectedCheck={false}
      onPress={onPress}
      style={[
        { borderRadius: theme.custom.radius.chip },
        selected
          ? { backgroundColor: theme.colors.primary, borderColor: theme.colors.primary }
          : { backgroundColor: theme.colors.surface, borderColor: theme.colors.outlineVariant },
      ]}
      textStyle={[styles.text, { color: selected ? theme.colors.onPrimary : theme.colors.onSurface }]}
      accessibilityState={{ selected }}
    >
      {label}
    </Chip>
  )
}

const styles = StyleSheet.create({
  row: {
    gap: 6,
    paddingBottom: 2,
  },
  text: {
    fontWeight: '600',
  },
})
