import { useState } from 'react'

import { getProblemKind } from '@/shared/api/problemKind'

import {
  useDeleteLeague,
  useDisableLeagueMonitoring,
  useEnableLeagueMonitoring,
  useUnlockLeagueForSync,
} from '../api/generated/leaguesApi'
import { type LeagueCommand, type LeagueDialog } from './leagues.types'
import { useLeagueMutationCallbacks } from './useLeagueMutationCallbacks'

// Confirmation shown in a snackbar after a successful change.
export type LeagueFeedback = 'create' | 'edit' | LeagueCommand

// Dialogs of the league actions (edit, monitoring, unlock, delete) shared by the leagues list and the details page,
// plus the create dialog of the list. Owns the open dialog, the commands sent straight from a dialog and the last
// success message; the create and edit dialogs own their mutation (useLeagueFormViewModel).
export const useLeagueDialogs = () => {
  const mutationCallbacks = useLeagueMutationCallbacks()

  const [dialog, setDialog] = useState<LeagueDialog | null>(null)
  const [isCreateOpen, setCreateOpen] = useState(false)
  const [feedback, setFeedback] = useState<LeagueFeedback | null>(null)
  // Kept apart from the message, so the snackbar does not lose its text while it fades out.
  const [isFeedbackVisible, setFeedbackVisible] = useState(false)

  const complete = (done: LeagueFeedback) => {
    setDialog(null)
    setCreateOpen(false)
    setFeedback(done)
    setFeedbackVisible(true)
  }

  const commandOptions = (done: LeagueFeedback) => ({ mutation: mutationCallbacks(() => complete(done)) })

  const commands = {
    monitor: useEnableLeagueMonitoring(commandOptions('monitor')),
    unmonitor: useDisableLeagueMonitoring(commandOptions('unmonitor')),
    unlock: useUnlockLeagueForSync(commandOptions('unlock')),
    delete: useDeleteLeague(commandOptions('delete')),
  } satisfies Record<LeagueCommand, unknown>

  // The command of the open dialog; the edit dialog owns its own mutation.
  const activeCommand = !dialog || dialog.kind === 'edit' ? undefined : commands[dialog.kind]

  return {
    dialog,
    isCommandPending: activeCommand?.isPending ?? false,
    commandError: activeCommand?.error ? getProblemKind(activeCommand.error) : undefined,
    openDialog: (next: LeagueDialog) => {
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
        commands[dialog.kind].mutate({ leagueId: dialog.league.id })
      }
    },
    // Called by the edit dialog after its own save; the queries are already invalidated.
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

export type LeagueDialogsState = ReturnType<typeof useLeagueDialogs>
