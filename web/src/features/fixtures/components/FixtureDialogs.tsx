import { useTranslation } from 'react-i18next'
import { Alert, Snackbar } from '@mui/material'

import { type FixtureDialogsState } from '../model/useFixtureDialogs'
import { FixtureConfirmDialog } from './FixtureConfirmDialog'
import { FixtureEditDialog } from './FixtureEditDialog'

interface FixtureDialogsProps {
  dialogs: FixtureDialogsState
}

// View of useFixtureDialogs: the open action dialog and the success snackbar, shared by the list and the details page.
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
      {dialogs.dialog && dialogs.dialog.kind !== 'edit' && (
        <FixtureConfirmDialog
          command={dialogs.dialog.kind}
          fixture={dialogs.dialog.fixture}
          isPending={dialogs.isCommandPending}
          error={dialogs.commandError}
          onClose={dialogs.closeDialog}
          onConfirm={dialogs.confirmCommand}
        />
      )}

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
