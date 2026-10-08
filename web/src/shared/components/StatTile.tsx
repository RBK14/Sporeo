import { type ReactNode } from 'react'
import { Box, Card, Typography } from '@mui/material'
import { alpha } from '@mui/material/styles'

import { type PaletteColorKey } from '@/shared/themes'

interface StatTileProps {
  label: string
  value: ReactNode
  icon: ReactNode
  color?: PaletteColorKey
}

export const StatTile = ({ label, value, icon, color = 'primary' }: StatTileProps) => (
  <Card
    variant="outlined"
    sx={{ borderRadius: 2, height: '100%', p: 2.25, display: 'flex', alignItems: 'center', gap: 2 }}
  >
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
  </Card>
)
