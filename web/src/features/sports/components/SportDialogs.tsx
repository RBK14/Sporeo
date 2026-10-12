import { useTranslation } from 'react-i18next'
import { Alert, Snackbar } from '@mui/material'

import { type SportDialogsState } from '../model/useSportDialogs'
import { SportDeleteDialog } from './SportDeleteDialog'
import { SportFormDialog } from './SportFormDialog'

interface SportDialogsProps {
  dialogs: SportDialogsState
}

// View of useSportDialogs: the open create, rename or delete dialog and the success snackbar.
export const SportDialogs = ({ dialogs }: SportDialogsProps) => {
  const { t } = useTranslation()

  return (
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

      <Snackbar
        open={dialogs.isFeedbackVisible}
        autoHideDuration={4000}
        onClose={dialogs.dismissFeedback}
        anchorOrigin={{ vertical: 'bottom', horizontal: 'center' }}
      >
        <Alert severity="success" variant="filled" onClose={dialogs.dismissFeedback}>
          {dialogs.feedback && t(`sports.feedback.${dialogs.feedback}`)}
        </Alert>
      </Snackbar>
    </>
  )
}
