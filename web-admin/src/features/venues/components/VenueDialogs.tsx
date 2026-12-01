// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type VenueDialogsState } from '../model/useVenueDialogs'
import { VenueConfirmDialog } from './VenueConfirmDialog'
import { VenueCreateDialog } from './VenueCreateDialog'
import { VenueEditDialog } from './VenueEditDialog'
import { VenueLocationDialog } from './VenueLocationDialog'

interface VenueDialogsProps {
  dialogs: VenueDialogsState
}

// View of useVenueDialogs: the open action or create dialog, shared by the list and the details page.
export const VenueDialogs = ({ dialogs }: VenueDialogsProps) => {
  const { dialog } = dialogs

  return (
    <>
      {dialog?.kind === 'edit' && (
        <VenueEditDialog venue={dialog.venue} onClose={dialogs.closeDialog} onSaved={dialogs.completeEdit} />
      )}
      {dialog?.kind === 'location' && (
        <VenueLocationDialog venue={dialog.venue} onClose={dialogs.closeDialog} onSaved={dialogs.completeLocation} />
      )}
      {dialog && dialog.kind !== 'edit' && dialog.kind !== 'location' && (
        <VenueConfirmDialog
          command={dialog.kind}
          venue={dialog.venue}
          isPending={dialogs.isCommandPending}
          error={dialogs.commandError}
          onClose={dialogs.closeDialog}
          onConfirm={dialogs.confirmCommand}
        />
      )}
      {dialogs.isCreateOpen && <VenueCreateDialog onClose={dialogs.closeCreate} onSaved={dialogs.completeCreate} />}
    </>
  )
}
