// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ReactNode } from 'react'
import { Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, Typography } from '@mui/material'
import WarningAmberIcon from '@mui/icons-material/WarningAmber'

import { FormAlert } from './FormAlert'

interface ConfirmDialogProps {
  title: string
  message: ReactNode
  // What else the action does, listed under the message.
  consequences?: readonly string[]
  // A small print below the consequences (e.g. that a deletion is soft).
  note?: string
  // A warning or an error color marks a risky action with a warning icon.
  color: 'primary' | 'warning' | 'error'
  // The failure of the last attempt, already translated.
  errorMessage?: string
  backLabel: string
  confirmLabel: string
  isPending: boolean
  onClose: () => void
  onConfirm: () => void
}

// Confirms an admin action sent without further input (e.g. a delete or a return to synchronization).
export const ConfirmDialog = ({
  title,
  message,
  consequences = [],
  note,
  color,
  errorMessage,
  backLabel,
  confirmLabel,
  isPending,
  onClose,
  onConfirm,
}: ConfirmDialogProps) => (
  <Dialog open onClose={onClose} maxWidth="xs" fullWidth>
    <DialogTitle sx={{ fontWeight: 'fontWeightBold', display: 'flex', alignItems: 'center', gap: 1 }}>
      {color !== 'primary' && <WarningAmberIcon sx={{ color: `${color}.main` }} />}
      {title}
    </DialogTitle>
    <DialogContent>
      {errorMessage && (
        <FormAlert severity="error" sx={{ mb: 2 }}>
          {errorMessage}
        </FormAlert>
      )}
      <Typography variant="body2">{message}</Typography>
      {consequences.length > 0 && (
        <Box component="ul" sx={{ mt: 1.5, mb: 0, pl: 2.5, typography: 'body2', color: 'text.secondary' }}>
          {consequences.map((consequence) => (
            <li key={consequence}>{consequence}</li>
          ))}
        </Box>
      )}
      {note && (
        <Typography variant="caption" component="p" sx={{ mt: 1.5, color: 'text.disabled' }}>
          {note}
        </Typography>
      )}
    </DialogContent>
    <DialogActions sx={{ px: 3, pb: 2 }}>
      <Button color="inherit" onClick={onClose} disabled={isPending}>
        {backLabel}
      </Button>
      <Button variant="contained" color={color} disableElevation onClick={onConfirm} loading={isPending}>
        {confirmLabel}
      </Button>
    </DialogActions>
  </Dialog>
)
