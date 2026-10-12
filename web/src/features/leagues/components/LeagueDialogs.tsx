import { useTranslation } from 'react-i18next'
import { Alert, Snackbar } from '@mui/material'

import { type LeagueDialogsState } from '../model/useLeagueDialogs'
import { LeagueConfirmDialog } from './LeagueConfirmDialog'
import { LeagueFormDialog } from './LeagueFormDialog'

interface LeagueDialogsProps {
  dialogs: LeagueDialogsState
}

// View of useLeagueDialogs: the open action or create dialog and the success snackbar, shared by the list and the
// details page.
export const LeagueDialogs = ({ dialogs }: LeagueDialogsProps) => {
  const { t } = useTranslation()

  return (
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

      <Snackbar
        open={dialogs.isFeedbackVisible}
        autoHideDuration={4000}
        onClose={dialogs.dismissFeedback}
        anchorOrigin={{ vertical: 'bottom', horizontal: 'center' }}
      >
        <Alert severity="success" variant="filled" onClose={dialogs.dismissFeedback}>
          {dialogs.feedback && t(`leagues.feedback.${dialogs.feedback}`)}
        </Alert>
      </Snackbar>
    </>
  )
}
