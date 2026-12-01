// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { Alert, Snackbar } from '@mui/material'

import { getErrorMessage } from '@/shared/i18n/errorMessage'
import { notify, useNotificationStore } from '@/shared/notifications/notificationStore'

const SUCCESS_HIDE_MS = 4000
// An error takes longer to read and to act on.
const ERROR_HIDE_MS = 6000

// View of notificationStore, mounted once for the whole app.
export const NotificationSnackbar = () => {
  const { t } = useTranslation()
  const { notification, isVisible, id } = useNotificationStore()

  return (
    <Snackbar
      key={id}
      open={isVisible}
      autoHideDuration={notification?.severity === 'error' ? ERROR_HIDE_MS : SUCCESS_HIDE_MS}
      onClose={(_, reason) => {
        // A click elsewhere must not hide an error before it is read.
        if (reason !== 'clickaway') {
          notify.dismiss()
        }
      }}
      anchorOrigin={{ vertical: 'bottom', horizontal: 'center' }}
    >
      <Alert
        severity={notification?.severity}
        variant="filled"
        onClose={notify.dismiss}
        sx={{ maxWidth: 560 }}
      >
        {notification &&
          (notification.severity === 'success' ? t(notification.key) : getErrorMessage(t, notification.error))}
      </Alert>
    </Snackbar>
  )
}
