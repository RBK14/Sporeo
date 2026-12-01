// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ComponentType, type ReactNode } from 'react'
import { Paper, type SvgIconProps, Typography } from '@mui/material'

interface PagePlaceholderProps {
  icon: ComponentType<SvgIconProps>
  title: string
  message: string
  action?: ReactNode
}

// Full-page card for routes that have no real content to show (not built yet, not found).
export const PagePlaceholder = ({ icon: Icon, title, message, action }: PagePlaceholderProps) => (
  <Paper
    variant="outlined"
    sx={{
      display: 'flex',
      flexDirection: 'column',
      alignItems: 'center',
      gap: 1,
      py: 8,
      px: 3,
      borderRadius: 2,
      textAlign: 'center',
    }}
  >
    <Icon sx={{ fontSize: 40, color: 'text.disabled' }} aria-hidden />
    <Typography variant="h6" component="h1" sx={{ fontWeight: 'fontWeightBold' }}>
      {title}
    </Typography>
    <Typography variant="body2" sx={{ color: 'text.secondary' }}>
      {message}
    </Typography>
    {action}
  </Paper>
)
