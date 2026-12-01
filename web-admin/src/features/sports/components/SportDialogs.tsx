// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type SportDialogsState } from '../model/useSportDialogs'
import { SportDeleteDialog } from './SportDeleteDialog'
import { SportFormDialog } from './SportFormDialog'

interface SportDialogsProps {
  dialogs: SportDialogsState
}

// View of useSportDialogs: the open create, rename or delete dialog.
export const SportDialogs = ({ dialogs }: SportDialogsProps) => (
  <>
    {dialogs.dialog?.kind === 'edit' && (
      <SportFormDialog sport={dialogs.dialog.sport} onClose={dialogs.closeDialog} onSaved={dialogs.completeEdit} />
    )}
    {dialogs.dialog?.kind === 'delete' && (
      <SportDeleteDialog
        sport={dialogs.dialog.sport}
        isPending={dialogs.isDeletePending}
        error={dialogs.deleteError}
        onClose={dialogs.closeDialog}
        onConfirm={dialogs.confirmDelete}
      />
    )}
    {dialogs.isCreateOpen && <SportFormDialog onClose={dialogs.closeCreate} onSaved={dialogs.completeCreate} />}
  </>
)
