// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useState } from 'react'

import { notify } from '@/shared/notifications/notificationStore'
import { toCount } from '@/shared/utils/toCount'

import { type RetryVenueGeocodingResponse } from '../api/generated/models'
import { useDeleteVenue, useRetryVenueGeocoding, useUnlockVenueForSync } from '../api/generated/venuesApi'
import { type VenueCommand, type VenueDialog } from './venues.types'
import { useVenueGeocodingRetryCallbacks, useVenueMutationCallbacks } from './useVenueMutationCallbacks'

// Confirmation shown in a snackbar after a successful change. A geocoding retry is skipped when the venue has got its
// coordinates (or been deleted) since the list was loaded.
export type VenueFeedback = 'create' | 'edit' | 'location' | 'retryGeocodingSkipped' | VenueCommand

// Dialogs of the venue actions (edit, location, geocoding retry, unlock, delete) shared by the venues list and the
// details page, plus the create dialog of the list. Owns the open dialog and the commands sent straight from a
// dialog; a success is reported through notify (the snackbar of the panel). The create, edit and location dialogs
// own their mutation (useVenueCreateViewModel, useVenueEditViewModel, useVenueLocationViewModel).
export const useVenueDialogs = () => {
  const mutationCallbacks = useVenueMutationCallbacks()
  const retryCallbacks = useVenueGeocodingRetryCallbacks()

  const [dialog, setDialog] = useState<VenueDialog | null>(null)
  const [isCreateOpen, setCreateOpen] = useState(false)

  const complete = (done: VenueFeedback) => {
    setDialog(null)
    setCreateOpen(false)
    notify.success(`venues.feedback.${done}`)
  }

  const commands = {
    retryGeocoding: useRetryVenueGeocoding({
      mutation: retryCallbacks(({ queued }: RetryVenueGeocodingResponse) =>
        complete(toCount(queued) > 0 ? 'retryGeocoding' : 'retryGeocodingSkipped'),
      ),
    }),
    unlock: useUnlockVenueForSync({ mutation: mutationCallbacks(() => complete('unlock')) }),
    delete: useDeleteVenue({ mutation: mutationCallbacks(() => complete('delete')) }),
  } satisfies Record<VenueCommand, unknown>

  // The command of the open dialog; the edit and location dialogs own their mutation.
  const activeCommand =
    !dialog || dialog.kind === 'edit' || dialog.kind === 'location' ? undefined : commands[dialog.kind]

  return {
    dialog,
    isCommandPending: activeCommand?.isPending ?? false,
    commandError: activeCommand?.error ?? undefined,
    openDialog: (next: VenueDialog) => {
      // An error belongs to the dialog it happened in.
      Object.values(commands).forEach((command) => command.reset())
      setDialog(next)
    },
    closeDialog: () => {
      if (!activeCommand?.isPending) {
        setDialog(null)
      }
    },
    confirmCommand: () => {
      if (!dialog) {
        return
      }

      const venueId = dialog.venue.id
      switch (dialog.kind) {
        case 'retryGeocoding':
          commands.retryGeocoding.mutate({ data: { venueIds: [venueId] } })
          break
        case 'unlock':
          commands.unlock.mutate({ venueId })
          break
        case 'delete':
          commands.delete.mutate({ venueId })
          break
      }
    },
    // Called by the edit and location dialogs after their own save; the queries are already invalidated.
    completeEdit: () => complete('edit'),
    completeLocation: () => complete('location'),

    isCreateOpen,
    openCreate: () => setCreateOpen(true),
    closeCreate: () => setCreateOpen(false),
    completeCreate: () => complete('create'),
  }
}

export type VenueDialogsState = ReturnType<typeof useVenueDialogs>
