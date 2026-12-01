// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ReactElement } from 'react'
import { IconButton, Tooltip } from '@mui/material'

export interface RowAction {
  key: string
  icon: ReactElement
  // Accessible name, naming the record (e.g. "Delete Football").
  label: string
  hint: string
  color?: 'warning' | 'error'
  isAvailable: boolean
  onClick: () => void
}

interface RowActionsProps {
  actions: readonly RowAction[]
}

// Icon buttons of a table row. Every action keeps its slot, so the icons line up across rows.
export const RowActions = ({ actions }: RowActionsProps) =>
  actions.map(({ key, icon, label, hint, color, isAvailable, onClick }) =>
    isAvailable ? (
      <Tooltip key={key} title={hint}>
        <IconButton
          size="small"
          aria-label={label}
          onClick={onClick}
          sx={color ? { '&:hover': { color: `${color}.main` } } : undefined}
        >
          {icon}
        </IconButton>
      </Tooltip>
    ) : (
      <IconButton key={key} size="small" disabled aria-hidden sx={{ visibility: 'hidden' }}>
        {icon}
      </IconButton>
    ),
  )
