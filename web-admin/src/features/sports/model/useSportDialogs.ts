// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useState } from 'react'

import { notify } from '@/shared/notifications/notificationStore'

import { useDeleteSport } from '../api/generated/sportsApi'
import { type SportDialog } from './sports.types'
import { useSportMutationCallbacks } from './useSportMutationCallbacks'

// Confirmation shown in a snackbar after a successful change.
export type SportFeedback = 'create' | 'edit' | 'delete'

// Dialogs of the sports page: create, rename and delete. Owns the open dialog and the delete mutation sent straight
// from its dialog; a success is reported through notify (the snackbar of the panel). The create and rename dialogs
// own their mutations (useSportFormViewModel).
export const useSportDialogs = () => {
  const mutationCallbacks = useSportMutationCallbacks()

  const [dialog, setDialog] = useState<SportDialog | null>(null)
  const [isCreateOpen, setCreateOpen] = useState(false)

  const complete = (done: SportFeedback) => {
    setDialog(null)
    setCreateOpen(false)
    notify.success(`sports.feedback.${done}`)
  }

  const deletion = useDeleteSport({ mutation: mutationCallbacks(() => complete('delete')) })

  return {
    dialog,
    isDeletePending: deletion.isPending,
    deleteError: deletion.error ?? undefined,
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
  }
}

export type SportDialogsState = ReturnType<typeof useSportDialogs>
