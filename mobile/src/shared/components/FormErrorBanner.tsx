// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { StyleSheet, View } from 'react-native'
import { Icon, Text } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { type ApiError } from '@/shared/api/apiError'
import { getErrorMessage } from '@/shared/i18n/errorMessage'
import { useAppTheme } from '@/shared/theme'

interface FormErrorBannerProps {
  // What the fields do not show of a rejected request (see getFormError); nothing is rendered without it.
  error: ApiError | undefined
  // Said instead of the message of the error, e.g. the countdown of a rate limit.
  message?: string
}

// The error of a form as a whole, above its submit button. Field errors go under their fields instead.
export function FormErrorBanner({ error, message }: FormErrorBannerProps) {
  const { t } = useTranslation()
  const theme = useAppTheme()

  if (!error) {
    return null
  }

  return (
    <View
      style={[styles.banner, { backgroundColor: theme.colors.errorContainer, borderRadius: theme.custom.radius.block }]}
      accessibilityRole="alert"
      accessibilityLiveRegion="polite"
    >
      <Icon source="alert-circle-outline" size={20} color={theme.colors.onErrorContainer} />
      <Text variant="bodyMedium" style={[styles.text, { color: theme.colors.onErrorContainer }]}>
        {message ?? getErrorMessage(t, error)}
      </Text>
    </View>
  )
}

const styles = StyleSheet.create({
  banner: {
    flexDirection: 'row',
    alignItems: 'flex-start',
    gap: 10,
    paddingHorizontal: 14,
    paddingVertical: 12,
  },
  text: {
    flex: 1,
  },
})
