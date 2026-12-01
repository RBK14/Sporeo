// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ReactNode } from 'react'
import { Box, Typography } from '@mui/material'

interface InfoSectionProps {
  title: string
  // DetailField rows.
  children: ReactNode
}

// A titled group of label/value rows (a description list) inside the details card of a details page.
export const InfoSection = ({ title, children }: InfoSectionProps) => (
  <Box component="section">
    <Typography
      variant="caption"
      component="h3"
      sx={{ fontWeight: 'fontWeightBold', color: 'text.secondary', textTransform: 'uppercase', letterSpacing: '0.05em' }}
    >
      {title}
    </Typography>
    <Box component="dl" sx={{ m: 0, mt: 0.5 }}>
      {children}
    </Box>
  </Box>
)
