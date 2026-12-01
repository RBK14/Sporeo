// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { StyleSheet } from 'react-native'
import { Button } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { useAppTheme } from '@/shared/theme'

interface SubmitButtonProps {
  label: string
  onPress: () => void
  isBusy: boolean
  // After a 429: the button waits for Retry-After and says how long.
  retrySecondsLeft: number
  // An action that removes something for good is in the colours of an error.
  isDestructive?: boolean
}

// The main action of an auth form: busy while the request runs, counting down after a rate limit.
export function SubmitButton({ label, onPress, isBusy, retrySecondsLeft, isDestructive = false }: SubmitButtonProps) {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const isWaiting = retrySecondsLeft > 0

  return (
    <Button
      mode="contained"
      onPress={onPress}
      loading={isBusy}
      disabled={isBusy || isWaiting}
      buttonColor={isDestructive ? theme.colors.error : undefined}
      textColor={isDestructive ? theme.colors.onError : undefined}
      contentStyle={styles.content}
      labelStyle={styles.label}
    >
      {isWaiting ? t('errors.retryIn', { seconds: retrySecondsLeft }) : label}
    </Button>
  )
}

const styles = StyleSheet.create({
  content: {
    height: 48,
  },
  label: {
    fontWeight: '700',
  },
})
