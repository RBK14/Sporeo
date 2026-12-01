// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ReactNode } from 'react'
import { createLink, type LinkOptions } from '@tanstack/react-router'
import { Box, Card, CardActionArea, Tooltip, Typography } from '@mui/material'
import { alpha } from '@mui/material/styles'

import { type PaletteColorKey } from '@/shared/themes'

const CardActionLink = createLink(CardActionArea)

interface StatTileProps {
  label: string
  value: ReactNode
  icon: ReactNode
  color?: PaletteColorKey
  // Makes the whole tile a link, e.g. to a list filtered by the counted records.
  link?: LinkOptions
  // Explains how the value is counted; shown as a tooltip and announced by screen readers.
  hint?: string
}

export const StatTile = ({ label, value, icon, color = 'primary', link, hint }: StatTileProps) => {
  const content = (
    <Box sx={{ p: 2.25, height: '100%', display: 'flex', alignItems: 'center', gap: 2 }}>
      <Box
        aria-hidden
        sx={{
          width: 44,
          height: 44,
          borderRadius: 2,
          flexShrink: 0,
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'center',
          color: `${color}.main`,
          bgcolor: (theme) => alpha(theme.palette[color].main, 0.1),
        }}
      >
        {icon}
      </Box>
      <Box sx={{ minWidth: 0 }}>
        <Typography
          variant="h5"
          component="p"
          sx={{ fontWeight: 'fontWeightBold', lineHeight: 1.1, fontVariantNumeric: 'tabular-nums' }}
        >
          {value}
        </Typography>
        <Typography variant="body2" sx={{ color: 'text.secondary', fontWeight: 'fontWeightMedium' }}>
          {label}
        </Typography>
      </Box>
    </Box>
  )

  const card = (
    <Card
      variant="outlined"
      aria-description={link ? undefined : hint}
      sx={{
        borderRadius: 2,
        height: '100%',
        transition: (theme) => theme.transitions.create(['border-color', 'transform']),
        ...(link && { '&:hover': { borderColor: `${color}.main`, transform: 'translateY(-1px)' } }),
      }}
    >
      {link ? (
        <CardActionLink {...link} aria-description={hint} sx={{ height: '100%' }}>
          {content}
        </CardActionLink>
      ) : (
        content
      )}
    </Card>
  )

  // describeChild keeps the label as the accessible name instead of replacing it with the hint.
  return hint ? (
    <Tooltip title={hint} describeChild>
      {card}
    </Tooltip>
  ) : (
    card
  )
}
