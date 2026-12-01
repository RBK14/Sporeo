// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { create } from 'zustand'

import { type ApiError } from '@/shared/api/apiError'

// The messages the snackbar can say on its own (an error says its own message unless given one of these). Listed,
// so a key that needs interpolation never ends up here.
export type FeedbackKey =
  | 'errors.refreshFailed'
  | 'common.errors.mapsUnavailable'
  | 'auth.session.expired'
  | 'account.signOutEverywhere.done'
  | 'account.deleteAccount.done'

export interface FeedbackAction {
  label: 'errors.retryAction' | 'auth.signIn.submit'
  onPress: () => void
}

// An info is an i18n key, a failure the API error (or a key for its context) – both are translated when shown, so they
// follow the language.
export type Feedback =
  | { severity: 'info'; key: FeedbackKey; action?: FeedbackAction }
  | { severity: 'error'; error: ApiError; key?: FeedbackKey; action?: FeedbackAction }

interface FeedbackState {
  feedback: Feedback | null
  // Kept apart from the feedback, so the snackbar does not lose its text while it fades out.
  isVisible: boolean
  // Changes with every feedback, so a newer one restarts the auto-hide timer.
  id: number
}

// The snackbar of the whole app (FeedbackSnackbar): a short message no screen shows in place, e.g. a failed refresh
// of data still on screen or an error of a filter's options. One at a time – a newer message replaces the previous
// one instead of stacking on top of it.
export const useFeedbackStore = create<FeedbackState>()(() => ({ feedback: null, isVisible: false, id: 0 }))

const show = (feedback: Feedback) => useFeedbackStore.setState(({ id }) => ({ feedback, isVisible: true, id: id + 1 }))

interface ErrorOptions {
  // Said instead of the message of the error, e.g. "Could not refresh the data."
  key?: FeedbackKey
  action?: FeedbackAction
}

// Usable outside React as well (see the global error handling in queryClient.ts).
export const notify = {
  info: (key: FeedbackKey, action?: FeedbackAction) => show({ severity: 'info', key, action }),
  error: (error: ApiError, { key, action }: ErrorOptions = {}) => show({ severity: 'error', error, key, action }),
  dismiss: () => useFeedbackStore.setState({ isVisible: false }),
}
