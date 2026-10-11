import { useState } from 'react'

import { getProblemKind } from '@/shared/api/problemKind'

import { useCancelFixture, useDeleteFixture, useUnlockFixtureForSync } from '../api/generated/fixturesApi'
import { type FixtureCommand, type FixtureDialog } from './fixtures.types'
import { useInvalidateFixtureQueries } from './useInvalidateFixtureQueries'

// Confirmation shown in a snackbar after a successful change.
export type FixtureFeedback = 'edit' | FixtureCommand

// Dialogs of the fixture actions (edit, cancel, unlock, delete) shared by the fixtures list and the details page.
// Owns the open dialog, the command mutations and the last success message; every change is a single mutation
// followed by invalidation of everything that shows the fixture.
export const useFixtureDialogs = () => {
  const invalidateFixture = useInvalidateFixtureQueries()

  const [dialog, setDialog] = useState<FixtureDialog | null>(null)
  const [feedback, setFeedback] = useState<FixtureFeedback | null>(null)
  // Kept apart from the message, so the snackbar does not lose its text while it fades out.
  const [isFeedbackVisible, setFeedbackVisible] = useState(false)

  const complete = (done: FixtureFeedback) => {
    setDialog(null)
    setFeedback(done)
    setFeedbackVisible(true)
  }

  const commandOptions = (command: FixtureCommand) => ({
    mutation: {
      onSuccess: async (_: void, { fixtureId }: { fixtureId: string }) => {
        // Stays pending until the data is reloaded, so the fixture never shows its old state after the dialog closes.
        await invalidateFixture(fixtureId)
        complete(command)
      },
      onError: (error: Parameters<typeof getProblemKind>[0], { fixtureId }: { fixtureId: string }) => {
        // The fixture was changed or removed meanwhile – reload it, so the view shows why the command failed.
        const kind = getProblemKind(error)
        if (kind === 'conflict' || kind === 'notFound') {
          void invalidateFixture(fixtureId)
        }
      },
    },
  })

  const commands = {
    cancel: useCancelFixture(commandOptions('cancel')),
    unlock: useUnlockFixtureForSync(commandOptions('unlock')),
    delete: useDeleteFixture(commandOptions('delete')),
  } satisfies Record<FixtureCommand, unknown>

  const activeCommand = dialog && dialog.kind !== 'edit' ? commands[dialog.kind] : undefined

  return {
    dialog,
    isCommandPending: activeCommand?.isPending ?? false,
    commandError: activeCommand?.error ? getProblemKind(activeCommand.error) : undefined,
    openDialog: (next: FixtureDialog) => {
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
      if (dialog && dialog.kind !== 'edit') {
        commands[dialog.kind].mutate({ fixtureId: dialog.fixture.id })
      }
    },
    // Called by the edit dialog after its own save; the queries are already invalidated.
    completeEdit: () => complete('edit'),

    feedback,
    isFeedbackVisible,
    dismissFeedback: () => setFeedbackVisible(false),
  }
}

export type FixtureDialogsState = ReturnType<typeof useFixtureDialogs>
