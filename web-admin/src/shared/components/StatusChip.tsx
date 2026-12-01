// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ReactElement } from 'react'
import { Chip } from '@mui/material'

import { type PaletteColorKey } from '@/shared/themes'

// 'neutral' is meant for values without a defined status color (e.g. a status unknown to the client).
export type StatusChipColor = PaletteColorKey | 'neutral'

interface StatusChipProps {
  label: string
  color?: StatusChipColor
  icon?: ReactElement
}

// Tinted chip: the palette `light` tone as background and the `dark` tone as text (see statusSurface in the theme).
export const StatusChip = ({ label, color = 'neutral', icon }: StatusChipProps) => (
  <Chip
    size="small"
    label={label}
    icon={icon}
    sx={{
      typography: 'caption',
      fontWeight: 'fontWeightBold',
      height: 22,
      // Lets the label truncate with an ellipsis inside a narrow container.
      maxWidth: '100%',
      bgcolor: color === 'neutral' ? 'background.default' : `${color}.light`,
      color: color === 'neutral' ? 'text.secondary' : `${color}.dark`,
      '& .MuiChip-icon': { color: 'inherit', fontSize: 14, ml: 0.75 },
    }}
  />
)
