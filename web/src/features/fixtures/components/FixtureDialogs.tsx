import { useTranslation } from 'react-i18next'
import { Alert, Snackbar } from '@mui/material'

import { type FixtureDialogsState } from '../model/useFixtureDialogs'
import { FixtureConfirmDialog } from './FixtureConfirmDialog'
import { FixtureCreateDialog } from './FixtureCreateDialog'
import { FixtureEditDialog } from './FixtureEditDialog'
import { FixtureStatusDialog } from './FixtureStatusDialog'

interface FixtureDialogsProps {
  dialogs: FixtureDialogsState
}

// View of useFixtureDialogs: the open action or create dialog and the success snackbar, shared by the list and the
// details page.
export const FixtureDialogs = ({ dialogs }: FixtureDialogsProps) => {
  const { t } = useTranslation()

  return (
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

      <Snackbar
        open={dialogs.isFeedbackVisible}
        autoHideDuration={4000}
        onClose={dialogs.dismissFeedback}
        anchorOrigin={{ vertical: 'bottom', horizontal: 'center' }}
      >
        <Alert severity="success" variant="filled" onClose={dialogs.dismissFeedback}>
          {dialogs.feedback && t(`fixtures.feedback.${dialogs.feedback}`)}
        </Alert>
      </Snackbar>
    </>
  )
}
