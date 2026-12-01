// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useState } from 'react'

import { useDeleteSeason, useSetCurrentSeason } from '@/features/seasons/api/generated/seasonsApi'
import { notify } from '@/shared/notifications/notificationStore'

import { type SeasonCommand, type SeasonDialog } from './leagues.types'
import { useSeasonMutationCallbacks } from './useLeagueMutationCallbacks'

// Confirmation shown in a snackbar after a successful change.
export type SeasonFeedback = 'create' | SeasonCommand

// Season management on the league details page (there is no separate seasons page): add, set current and delete.
// Owns the open dialog and the commands sent straight from the confirm dialog; a success is reported through notify
// (the snackbar of the panel). The add dialog owns its mutation
// (useSeasonCreateViewModel).
export const useLeagueSeasonDialogs = (leagueId: string) => {
  const mutationCallbacks = useSeasonMutationCallbacks(leagueId)

  const [dialog, setDialog] = useState<SeasonDialog | null>(null)
  const [isCreateOpen, setCreateOpen] = useState(false)

  const complete = (done: SeasonFeedback) => {
    setDialog(null)
    setCreateOpen(false)
    notify.success(`leagues.seasons.feedback.${done}`)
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
    commandError: activeCommand?.error ?? undefined,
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
