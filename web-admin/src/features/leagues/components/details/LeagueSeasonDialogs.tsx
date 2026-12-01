// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type LeagueDetails } from '../../model/leagues.types'
import { type LeagueSeasonDialogsState } from '../../model/useLeagueSeasonDialogs'
import { SeasonConfirmDialog } from './SeasonConfirmDialog'
import { SeasonCreateDialog } from './SeasonCreateDialog'

interface LeagueSeasonDialogsProps {
  // Unknown while the league is loading – no season dialog can be open then.
  league: LeagueDetails | undefined
  dialogs: LeagueSeasonDialogsState
}

// View of useLeagueSeasonDialogs: the open add or confirm dialog of a season.
export const LeagueSeasonDialogs = ({ league, dialogs }: LeagueSeasonDialogsProps) => (
  <>
    {league && dialogs.dialog && (
      <SeasonConfirmDialog
        command={dialogs.dialog.kind}
        season={dialogs.dialog.season}
        league={league}
        isPending={dialogs.isCommandPending}
        error={dialogs.commandError}
        onClose={dialogs.closeDialog}
        onConfirm={dialogs.confirmCommand}
      />
    )}
    {league && dialogs.isCreateOpen && (
      <SeasonCreateDialog leagueId={league.id} onClose={dialogs.closeCreate} onCreated={dialogs.completeCreate} />
    )}
  </>
)
