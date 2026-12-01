// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import RNDateTimePicker, { DateTimePickerAndroid } from '@react-native-community/datetimepicker'
import { useState } from 'react'
import { Platform, Pressable, StyleSheet, View } from 'react-native'
import { Button, Modal, Portal, TextInput } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { useAppTheme } from '@/shared/theme'
import { formatDate } from '@/shared/utils/formatters'

interface DateFieldProps {
  label: string
  value: Date | null
  onChange: (value: Date | null) => void
  minimumDate?: Date
  maximumDate?: Date
  clearLabel: string
  // false = no clear icon, e.g. when the field must always hold a date.
  clearable?: boolean
}

// Read-only text field that opens the native date picker; the clear icon resets the value.
export function DateField({
  label,
  value,
  onChange,
  minimumDate,
  maximumDate,
  clearLabel,
  clearable = true,
}: DateFieldProps) {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const [isIosPickerOpen, setIsIosPickerOpen] = useState(false)
  const [draft, setDraft] = useState<Date>(value ?? new Date())

  const initialDate = value ?? minimumDate ?? new Date()
  const showClear = clearable && value !== null

  const open = () => {
    if (Platform.OS === 'android') {
      DateTimePickerAndroid.open({
        value: initialDate,
        mode: 'date',
        minimumDate,
        maximumDate,
        onValueChange: (_event, date) => onChange(date),
      })
      return
    }

    setDraft(initialDate)
    setIsIosPickerOpen(true)
  }

  const confirmIos = () => {
    onChange(draft)
    setIsIosPickerOpen(false)
  }

  return (
    <View style={styles.container}>
      <Pressable onPress={open} accessibilityRole="button" accessibilityLabel={label}>
        <View pointerEvents="none">
          <TextInput
            mode="outlined"
            dense
            label={label}
            value={value ? formatDate(value) : ''}
            editable={false}
            outlineStyle={{ borderRadius: theme.custom.radius.block }}
            right={showClear ? undefined : <TextInput.Icon icon="calendar-blank-outline" />}
          />
        </View>
      </Pressable>
      {showClear && (
        <View style={styles.clear}>
          <TextInput.Icon icon="close" onPress={() => onChange(null)} accessibilityLabel={clearLabel} />
        </View>
      )}

      {Platform.OS === 'ios' && (
        <Portal>
          <Modal
            visible={isIosPickerOpen}
            onDismiss={() => setIsIosPickerOpen(false)}
            contentContainerStyle={[
              styles.modal,
              { backgroundColor: theme.colors.surface, borderRadius: theme.custom.radius.card },
            ]}
          >
            <RNDateTimePicker
              value={draft}
              mode="date"
              display="inline"
              minimumDate={minimumDate}
              maximumDate={maximumDate}
              onValueChange={(_event, date) => setDraft(date)}
            />
            <Button mode="contained" onPress={confirmIos}>
              {t('common.actions.done')}
            </Button>
          </Modal>
        </Portal>
      )}
    </View>
  )
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    justifyContent: 'center',
  },
  clear: {
    position: 'absolute',
    right: 0,
    top: 6,
    bottom: 0,
    justifyContent: 'center',
  },
  modal: {
    margin: 24,
    padding: 16,
    gap: 12,
  },
})
