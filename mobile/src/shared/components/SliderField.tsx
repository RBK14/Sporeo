// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import Slider from '@react-native-community/slider'
import { useState } from 'react'
import { StyleSheet, View } from 'react-native'
import { Text } from 'react-native-paper'

import { useAppTheme } from '@/shared/theme'

import { FieldLabel } from './FieldLabel'

interface SliderFieldProps {
  label: string
  value: number
  minimumValue: number
  maximumValue: number
  step: number
  formatValue: (value: number) => string
  // Called once the thumb is released – dragging only updates the displayed value.
  onChange: (value: number) => void
}

export function SliderField({ label, value, minimumValue, maximumValue, step, formatValue, onChange }: SliderFieldProps) {
  const theme = useAppTheme()
  // The value under the thumb while dragging; null = show the committed value.
  const [draft, setDraft] = useState<number | null>(null)

  return (
    <View>
      <View style={styles.header}>
        <FieldLabel>{label}</FieldLabel>
        <Text variant="labelLarge" style={{ color: theme.colors.primary }}>
          {formatValue(draft ?? value)}
        </Text>
      </View>
      <Slider
        value={value}
        minimumValue={minimumValue}
        maximumValue={maximumValue}
        step={step}
        onValueChange={setDraft}
        onSlidingComplete={(next) => {
          setDraft(null)
          onChange(next)
        }}
        minimumTrackTintColor={theme.colors.primary}
        maximumTrackTintColor={theme.colors.outlineVariant}
        thumbTintColor={theme.colors.primary}
        accessibilityLabel={label}
      />
    </View>
  )
}

const styles = StyleSheet.create({
  header: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
  },
})
