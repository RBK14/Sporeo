import { useState } from 'react'

import { getProblemKind } from '@/shared/api/problemKind'

import { useDeleteSport } from '../api/generated/sportsApi'
import { type SportDialog } from './sports.types'
import { useSportMutationCallbacks } from './useSportMutationCallbacks'

// Confirmation shown in a snackbar after a successful change.
export type SportFeedback = 'create' | 'edit' | 'delete'

// Dialogs of the sports page: create, rename and delete. Owns the open dialog, the delete mutation sent straight from
// its dialog and the last success message. The create and rename dialogs own their mutations (useSportFormViewModel).
export const useSportDialogs = () => {
  const mutationCallbacks = useSportMutationCallbacks()

  const [dialog, setDialog] = useState<SportDialog | null>(null)
  const [isCreateOpen, setCreateOpen] = useState(false)
  const [feedback, setFeedback] = useState<SportFeedback | null>(null)
  // Kept apart from the message, so the snackbar does not lose its text while it fades out.
  const [isFeedbackVisible, setFeedbackVisible] = useState(false)

  const complete = (done: SportFeedback) => {
    setDialog(null)
    setCreateOpen(false)
    setFeedback(done)
    setFeedbackVisible(true)
  }

  const deletion = useDeleteSport({ mutation: mutationCallbacks(() => complete('delete')) })

  return {
    dialog,
    isDeletePending: deletion.isPending,
    deleteError: deletion.error ? getProblemKind(deletion.error) : undefined,
    openDialog: (next: SportDialog) => {
      // An error belongs to the dialog it happened in.
      deletion.reset()
      setDialog(next)
    },
    closeDialog: () => {
      if (!deletion.isPending) {
        setDialog(null)
      }
    },
    confirmDelete: () => {
      if (dialog?.kind === 'delete') {
        deletion.mutate({ sportId: dialog.sport.id })
      }
    },
    // Called by the rename dialog after its own save; the queries are already invalidated.
    completeEdit: () => complete('edit'),

    isCreateOpen,
    openCreate: () => setCreateOpen(true),
    closeCreate: () => setCreateOpen(false),
    completeCreate: () => complete('create'),

    feedback,
    isFeedbackVisible,
    dismissFeedback: () => setFeedbackVisible(false),
  }
}

export type SportDialogsState = ReturnType<typeof useSportDialogs>
