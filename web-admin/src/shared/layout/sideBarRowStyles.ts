// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { alpha } from '@mui/material'
import { type Theme } from '@mui/material/styles'

export const SIDEBAR_ICON_SIZE = 20

export const sideBarIconSx = { minWidth: 0, color: 'inherit' }

// Shared by nav items and the collapse toggle so every sidebar row keeps the same icon column and hover.
export const sideBarRowSx = (theme: Theme, restingAlpha: number) => ({
  gap: 1.5,
  // Fixed horizontal padding keeps the icons in place while the sidebar collapses.
  px: '26px',
  color: alpha(theme.palette.common.white, restingAlpha),
  transition: theme.transitions.create(['background-color', 'color'], {
    duration: theme.transitions.duration.shortest,
  }),
  '&:hover': {
    bgcolor: alpha(theme.palette.common.white, 0.05),
    color: alpha(theme.palette.common.white, 0.9),
  },
})
