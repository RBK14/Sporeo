// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { Typography } from '@mui/material'

interface EmptyStateProps {
  message: string
}

export const EmptyState = ({ message }: EmptyStateProps) => (
  <Typography variant="body2" sx={{ color: 'text.disabled', textAlign: 'center', py: 4 }}>
    {message}
  </Typography>
)
