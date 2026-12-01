// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { StyleSheet, View } from 'react-native'
import { Button, Icon, Surface, Text } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { type ApiError } from '@/shared/api/apiError'
import { useIsOnline } from '@/shared/hooks/useIsOnline'
import { useRetryCountdown } from '@/shared/hooks/useRetryCountdown'
import { errorStateGroupOf, type ErrorStateGroup } from '@/shared/i18n/errorMessage'
import { useAppTheme } from '@/shared/theme'

const ICONS: Record<ErrorStateGroup, string> = {
  network: 'wifi-off',
  timeout: 'timer-sand',
  unavailable: 'cloud-alert-outline',
  rateLimited: 'timer-outline',
  unknown: 'alert-circle-outline',
}

interface ErrorStateProps {
  error: ApiError
  onRetry?: () => void
  // The retry is in flight: the button shows it instead of the screen jumping back to its loading state.
  isRetrying?: boolean
  // Said instead of the title and message of the error's kind, when the screen can tell more in its context.
  title?: string
  message?: string
  // 'screen' takes the place of the content; 'card' floats over content that stays visible (e.g. the map).
  variant?: 'screen' | 'card'
}

// What a screen shows in place of data it could not load: an icon, a title and a message chosen by the kind of the
// error, and a retry. After a 429 the retry waits for Retry-After.
export function ErrorState({
  error,
  onRetry,
  isRetrying = false,
  title,
  message,
  variant = 'screen',
}: ErrorStateProps) {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const isOnline = useIsOnline()
  // No answer while the device has a connection: the server is unreachable, not the internet.
  const group = error.kind === 'network' && isOnline ? 'unavailable' : errorStateGroupOf(error.kind)
  const secondsLeft = useRetryCountdown(error.kind === 'rateLimited' ? error.retryAt : undefined)
  const isWaiting = secondsLeft > 0

  const content = (
    <View style={styles.content} accessibilityLiveRegion="polite">
      <View
        style={[
          styles.iconTile,
          { backgroundColor: theme.colors.primaryContainer, borderRadius: theme.custom.radius.card },
        ]}
      >
        <Icon source={ICONS[group]} size={32} color={theme.colors.onPrimaryContainer} />
      </View>
      <Text variant="titleMedium" style={styles.center} accessibilityRole="alert">
        {title ?? t(`errors.states.${group}.title`)}
      </Text>
      <Text variant="bodyMedium" style={[styles.center, styles.message, { color: theme.colors.onSurfaceVariant }]}>
        {message ?? t(`errors.states.${group}.body`)}
      </Text>
      {onRetry && (
        <Button mode="contained" onPress={onRetry} loading={isRetrying} disabled={isRetrying || isWaiting}>
          {isWaiting ? t('errors.retryIn', { seconds: secondsLeft }) : t('common.states.retry')}
        </Button>
      )}
    </View>
  )

  if (variant === 'card') {
    return (
      <View style={[styles.scrim, { backgroundColor: theme.colors.backdrop }]}>
        <Surface
          elevation={3}
          style={[styles.card, { backgroundColor: theme.colors.surface, borderRadius: theme.custom.radius.card }]}
        >
          {content}
        </Surface>
      </View>
    )
  }

  return <View style={styles.screen}>{content}</View>
}

const styles = StyleSheet.create({
  screen: {
    flex: 1,
    justifyContent: 'center',
    padding: 32,
  },
  scrim: {
    ...StyleSheet.absoluteFill,
    alignItems: 'center',
    justifyContent: 'center',
    padding: 24,
  },
  card: {
    width: '100%',
    maxWidth: 360,
    paddingHorizontal: 24,
    paddingVertical: 28,
  },
  content: {
    alignItems: 'center',
    gap: 12,
  },
  iconTile: {
    width: 72,
    height: 72,
    alignItems: 'center',
    justifyContent: 'center',
    marginBottom: 4,
  },
  center: {
    textAlign: 'center',
  },
  message: {
    maxWidth: 300,
    marginBottom: 8,
  },
})
