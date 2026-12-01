// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ReactNode } from 'react'
import { Box, Typography } from '@mui/material'

interface DetailFieldProps {
  label: string
  // Rendered dimmed as "—" when empty.
  children?: ReactNode
}

// One label/value row of a description list (<dl>), label on the left, value on the right.
export const DetailField = ({ label, children }: DetailFieldProps) => {
  const isEmpty = children === null || children === undefined || children === ''

  return (
    <Box sx={{ display: 'grid', gridTemplateColumns: '112px minmax(0, 1fr)', columnGap: 2, py: 0.75 }}>
      <Typography component="dt" variant="body2" sx={{ color: 'text.secondary' }}>
        {label}
      </Typography>
      <Typography
        component="dd"
        variant="body2"
        sx={{ m: 0, minWidth: 0, overflowWrap: 'anywhere', color: isEmpty ? 'text.disabled' : 'text.primary' }}
      >
        {isEmpty ? '—' : children}
      </Typography>
    </Box>
  )
}
