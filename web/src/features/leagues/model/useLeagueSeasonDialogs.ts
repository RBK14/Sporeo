import { useState } from 'react'

import { useDeleteSeason, useSetCurrentSeason } from '@/features/seasons/api/generated/seasonsApi'
import { getProblemKind } from '@/shared/api/problemKind'
import { type Notify } from '@/shared/hooks/useFeedbackSnackbar'

import { type SeasonCommand, type SeasonDialog } from './leagues.types'
import { useSeasonMutationCallbacks } from './useLeagueMutationCallbacks'

// Confirmation shown in a snackbar after a successful change.
export type SeasonFeedback = 'create' | SeasonCommand

// Season management on the league details page (there is no separate seasons page): add, set current and delete.
// Owns the open dialog and the commands sent straight from the confirm dialog; a success is reported through notify
// (the page's feedback snackbar, shared with the league dialogs). The add dialog owns its mutation
// (useSeasonCreateViewModel).
export const useLeagueSeasonDialogs = (leagueId: string, notify: Notify) => {
  const mutationCallbacks = useSeasonMutationCallbacks(leagueId)

  const [dialog, setDialog] = useState<SeasonDialog | null>(null)
  const [isCreateOpen, setCreateOpen] = useState(false)

  const complete = (done: SeasonFeedback) => {
    setDialog(null)
    setCreateOpen(false)
    notify(`leagues.seasons.feedback.${done}`)
  }

  const commandOptions = (done: SeasonFeedback) => ({ mutation: mutationCallbacks(() => complete(done)) })

  const commands = {
    setCurrent: useSetCurrentSeason(commandOptions('setCurrent')),
    delete: useDeleteSeason(commandOptions('delete')),
  } satisfies Record<SeasonCommand, unknown>

  const activeCommand = dialog ? commands[dialog.kind] : undefined

  return {
    dialog,
    isCommandPending: activeCommand?.isPending ?? false,
    commandError: activeCommand?.error ? getProblemKind(activeCommand.error) : undefined,
    openDialog: (next: SeasonDialog) => {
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
      if (dialog) {
        commands[dialog.kind].mutate({ seasonId: dialog.season.id })
      }
    },

    isCreateOpen,
    openCreate: () => setCreateOpen(true),
    closeCreate: () => setCreateOpen(false),
    completeCreate: () => complete('create'),
  }
}

export type LeagueSeasonDialogsState = ReturnType<typeof useLeagueSeasonDialogs>
