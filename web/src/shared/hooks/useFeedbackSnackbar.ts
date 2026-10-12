import { useState } from 'react'
import { type ParseKeys } from 'i18next'

// The confirmation shown in a snackbar after a successful change. A page has one, shared by all of its dialogs, so a
// newer message replaces the previous one instead of stacking on top of it.
export const useFeedbackSnackbar = () => {
  const [message, setMessage] = useState<ParseKeys | null>(null)
  // Kept apart from the message, so the snackbar does not lose its text while it fades out.
  const [isVisible, setVisible] = useState(false)

  return {
    message,
    isVisible,
    show: (key: ParseKeys) => {
      setMessage(key)
      setVisible(true)
    },
    dismiss: () => setVisible(false),
  }
}

export type FeedbackSnackbarState = ReturnType<typeof useFeedbackSnackbar>

// What the dialogs of a page call after a successful change.
export type Notify = FeedbackSnackbarState['show']
