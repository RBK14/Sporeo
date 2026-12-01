// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useSegments } from 'expo-router'
import { useEffect } from 'react'
import { AccessibilityInfo } from 'react-native'
import { Snackbar } from 'react-native-paper'
import { useSafeAreaInsets } from 'react-native-safe-area-context'
import { useTranslation } from 'react-i18next'

import { notify, useFeedbackStore } from '@/shared/feedback/feedbackStore'
import { getErrorMessage } from '@/shared/i18n/errorMessage'
import { useAppTheme } from '@/shared/theme'

const INFO_DURATION_MS = 4000
// Long enough to reach the action.
const ACTION_DURATION_MS = 6000

// The one snackbar of the app (see notify). Mounted once in the root layout; over the tabs it sits above the tab bar.
export function FeedbackSnackbar() {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const insets = useSafeAreaInsets()
  const segments = useSegments()
  const { feedback, isVisible, id } = useFeedbackStore()

  const getMessage = (): string => {
    if (!feedback) {
      return ''
    }

    if (feedback.key) {
      return t(feedback.key)
    }

    return feedback.severity === 'error' ? getErrorMessage(t, feedback.error) : ''
  }

  const message = getMessage()

  // A screen reader does not move to the snackbar on its own.
  useEffect(() => {
    if (isVisible && message) {
      AccessibilityInfo.announceForAccessibility(message)
    }
    // Once per feedback, not on every language change.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [id])

  const isOverTabs = (segments as string[])[0] === '(tabs)'
  const action = feedback?.action

  return (
    <Snackbar
      key={id}
      visible={isVisible}
      onDismiss={notify.dismiss}
      duration={action ? ACTION_DURATION_MS : INFO_DURATION_MS}
      action={action ? { label: t(action.label), onPress: action.onPress } : undefined}
      wrapperStyle={{ bottom: insets.bottom + (isOverTabs ? theme.custom.size.tabBar : 0) }}
    >
      {message}
    </Snackbar>
  )
}
