import { useTranslation } from 'react-i18next'
import { Alert, Snackbar } from '@mui/material'

import { type FeedbackSnackbarState } from '@/shared/hooks/useFeedbackSnackbar'

interface FeedbackSnackbarProps {
  feedback: FeedbackSnackbarState
}

// View of useFeedbackSnackbar: the success message of the last change.
export const FeedbackSnackbar = ({ feedback }: FeedbackSnackbarProps) => {
  const { t } = useTranslation()

  return (
    <Snackbar
      open={feedback.isVisible}
      autoHideDuration={4000}
      onClose={feedback.dismiss}
      anchorOrigin={{ vertical: 'bottom', horizontal: 'center' }}
    >
      <Alert severity="success" variant="filled" onClose={feedback.dismiss}>
        {feedback.message && t(feedback.message)}
      </Alert>
    </Snackbar>
  )
}
