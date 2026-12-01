// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ParseKeys } from 'i18next'
import { create } from 'zustand'

import { type ApiError } from '@/shared/api/apiError'

// A success is an i18n key, a failure the API error – both are translated when shown, so they follow the language.
export type Notification = { severity: 'success'; key: ParseKeys } | { severity: 'error'; error: ApiError }

interface NotificationState {
  notification: Notification | null
  // Kept apart from the notification, so the snackbar does not lose its text while it fades out.
  isVisible: boolean
  // Changes with every notification, so a newer one restarts the auto-hide timer.
  id: number
}

// The snackbar of the whole panel (NotificationSnackbar): the confirmation of a change, or an error no screen shows
// itself. One at a time – a newer notification replaces the previous one instead of stacking on top of it.
export const useNotificationStore = create<NotificationState>()(() => ({ notification: null, isVisible: false, id: 0 }))

const show = (notification: Notification) =>
  useNotificationStore.setState(({ id }) => ({ notification, isVisible: true, id: id + 1 }))

// Usable outside React as well (see the global error handling in app/queryClient.ts).
export const notify = {
  success: (key: ParseKeys) => show({ severity: 'success', key }),
  error: (error: ApiError) => show({ severity: 'error', error }),
  dismiss: () => useNotificationStore.setState({ isVisible: false }),
}
