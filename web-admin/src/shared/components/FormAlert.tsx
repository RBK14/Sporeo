// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ReactNode } from 'react'
import { Alert, AlertTitle, Box, type AlertColor, type SxProps, type Theme } from '@mui/material'

interface FormAlertProps {
  severity: AlertColor
  title?: string
  children: ReactNode
  // A second line under the message, e.g. when a rate-limited request may be sent again.
  hint?: ReactNode
  // A way out (a text button or a link) shown under the message, not next to it: the message keeps the whole width of
  // a narrow form, and the icon stays at its first line.
  action?: ReactNode
  sx?: SxProps<Theme>
}

// The message of a form or a dialog that belongs to no single field: the failure of the last attempt, an invalid link,
// a confirmation. Shown above the fields; errors of a field go under the field.
export const FormAlert = ({ severity, title, children, hint, action, sx }: FormAlertProps) => (
  <Alert severity={severity} sx={sx}>
    {title && <AlertTitle>{title}</AlertTitle>}
    {children}
    {hint && (
      <Box component="span" sx={{ display: 'block', mt: 0.5, typography: 'caption', opacity: 0.85 }}>
        {hint}
      </Box>
    )}
    {action && <Box sx={{ mt: 0.75, ml: -1 }}>{action}</Box>}
  </Alert>
)
