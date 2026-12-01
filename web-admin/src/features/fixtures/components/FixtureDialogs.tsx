// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type FixtureDialogsState } from '../model/useFixtureDialogs'
import { FixtureConfirmDialog } from './FixtureConfirmDialog'
import { FixtureCreateDialog } from './FixtureCreateDialog'
import { FixtureEditDialog } from './FixtureEditDialog'
import { FixtureStatusDialog } from './FixtureStatusDialog'

interface FixtureDialogsProps {
  dialogs: FixtureDialogsState
}

// View of useFixtureDialogs: the open action or create dialog, shared by the list and the details page.
export const FixtureDialogs = ({ dialogs }: FixtureDialogsProps) => (
  <>
    {dialogs.dialog?.kind === 'edit' && (
      <FixtureEditDialog
        fixtureId={dialogs.dialog.fixture.id}
        onClose={dialogs.closeDialog}
        onSaved={dialogs.completeEdit}
      />
    )}
    {dialogs.dialog?.kind === 'status' && (
      <FixtureStatusDialog
        fixture={dialogs.dialog.fixture}
        isPending={dialogs.isCommandPending}
        error={dialogs.commandError}
        onClose={dialogs.closeDialog}
        onConfirm={dialogs.confirmStatusChange}
      />
    )}
    {dialogs.dialog && dialogs.dialog.kind !== 'edit' && dialogs.dialog.kind !== 'status' && (
      <FixtureConfirmDialog
        command={dialogs.dialog.kind}
        fixture={dialogs.dialog.fixture}
        isPending={dialogs.isCommandPending}
        error={dialogs.commandError}
        onClose={dialogs.closeDialog}
        onConfirm={dialogs.confirmCommand}
      />
    )}
    {dialogs.isCreateOpen && <FixtureCreateDialog onClose={dialogs.closeCreate} onCreated={dialogs.completeCreate} />}
  </>
)
