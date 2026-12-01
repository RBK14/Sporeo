// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { Box, CircularProgress, Typography } from '@mui/material'

interface LoadingStateProps {
  label: string
}

export const LoadingState = ({ label }: LoadingStateProps) => (
  <Box
    role="status"
    sx={{ display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', gap: 1.5, py: 8 }}
  >
    <CircularProgress aria-hidden />
    <Typography variant="body2" sx={{ color: 'text.secondary' }}>
      {label}
    </Typography>
  </Box>
)
