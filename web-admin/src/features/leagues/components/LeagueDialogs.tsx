// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type LeagueDialogsState } from '../model/useLeagueDialogs'
import { LeagueConfirmDialog } from './LeagueConfirmDialog'
import { LeagueFormDialog } from './LeagueFormDialog'

interface LeagueDialogsProps {
  dialogs: LeagueDialogsState
}

// View of useLeagueDialogs: the open action or create dialog, shared by the list and the details page.
export const LeagueDialogs = ({ dialogs }: LeagueDialogsProps) => (
  <>
    {dialogs.dialog?.kind === 'edit' && (
      <LeagueFormDialog league={dialogs.dialog.league} onClose={dialogs.closeDialog} onSaved={dialogs.completeEdit} />
    )}
    {dialogs.dialog && dialogs.dialog.kind !== 'edit' && (
      <LeagueConfirmDialog
        command={dialogs.dialog.kind}
        league={dialogs.dialog.league}
        isPending={dialogs.isCommandPending}
        error={dialogs.commandError}
        onClose={dialogs.closeDialog}
        onConfirm={dialogs.confirmCommand}
      />
    )}
    {dialogs.isCreateOpen && <LeagueFormDialog onClose={dialogs.closeCreate} onSaved={dialogs.completeCreate} />}
  </>
)
