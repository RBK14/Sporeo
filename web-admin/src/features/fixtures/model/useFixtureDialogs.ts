// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useState } from 'react'

import { notify } from '@/shared/notifications/notificationStore'

import { useChangeFixtureStatus, useDeleteFixture, useUnlockFixtureForSync } from '../api/generated/fixturesApi'
import { type FixtureCommand, type FixtureDialog } from './fixtures.types'
import { useFixtureMutationCallbacks } from './useFixtureMutationCallbacks'

// Confirmation shown in a snackbar after a successful change.
export type FixtureFeedback = 'create' | 'edit' | 'status' | FixtureCommand

// Dialogs of the fixture actions (edit, status change, unlock, delete) shared by the fixtures list and the details
// page, plus the create dialog of the list. Owns the open dialog and the mutations sent straight from a dialog; a
// success is reported through notify (the snackbar of the panel). Every change is a single mutation followed by
// invalidation of everything that shows the fixture.
export const useFixtureDialogs = () => {
  const mutationCallbacks = useFixtureMutationCallbacks()

  const [dialog, setDialog] = useState<FixtureDialog | null>(null)
  const [isCreateOpen, setCreateOpen] = useState(false)

  const complete = (done: FixtureFeedback) => {
    setDialog(null)
    setCreateOpen(false)
    notify.success(`fixtures.feedback.${done}`)
  }

  const commandOptions = (done: FixtureFeedback) => ({ mutation: mutationCallbacks(() => complete(done)) })

  const commands = {
    unlock: useUnlockFixtureForSync(commandOptions('unlock')),
    delete: useDeleteFixture(commandOptions('delete')),
  } satisfies Record<FixtureCommand, unknown>
  const statusChange = useChangeFixtureStatus(commandOptions('status'))

  // The mutation of the open dialog; the edit dialog owns its own.
  const activeMutation =
    !dialog || dialog.kind === 'edit' ? undefined : dialog.kind === 'status' ? statusChange : commands[dialog.kind]

  return {
    dialog,
    isCommandPending: activeMutation?.isPending ?? false,
    commandError: activeMutation?.error ?? undefined,
    openDialog: (next: FixtureDialog) => {
      // An error belongs to the dialog it happened in.
      Object.values(commands).forEach((command) => command.reset())
      statusChange.reset()
      setDialog(next)
    },
    closeDialog: () => {
      if (!activeMutation?.isPending) {
        setDialog(null)
      }
    },
    confirmCommand: () => {
      if (dialog && dialog.kind !== 'edit' && dialog.kind !== 'status') {
        commands[dialog.kind].mutate({ fixtureId: dialog.fixture.id })
      }
    },
    confirmStatusChange: (status: string) => {
      if (dialog?.kind === 'status') {
        statusChange.mutate({ fixtureId: dialog.fixture.id, data: { status } })
      }
    },
    // Called by the edit dialog after its own save; the queries are already invalidated.
    completeEdit: () => complete('edit'),

    // The create dialog owns its mutation, like the edit dialog.
    isCreateOpen,
    openCreate: () => setCreateOpen(true),
    closeCreate: () => setCreateOpen(false),
    completeCreate: () => complete('create'),
  }
}

export type FixtureDialogsState = ReturnType<typeof useFixtureDialogs>
