// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { Typography } from '@mui/material'

interface AuthPageHeaderProps {
  title: string
  description?: string
}

export const AuthPageHeader = ({ title, description }: AuthPageHeaderProps) => (
  <>
    <Typography variant="h5" component="h1" sx={{ fontWeight: 'fontWeightBold' }}>
      {title}
    </Typography>
    {description && (
      <Typography variant="body2" sx={{ mt: 0.5, color: 'text.secondary' }}>
        {description}
      </Typography>
    )}
  </>
)
