import { Box, Tooltip, Typography } from '@mui/material'
import { alpha } from '@mui/material/styles'

import { type PaletteColorKey } from '@/shared/themes'

import { StatusChip } from './StatusChip'

export interface StackedBarChartItem {
  key: string
  label: string
  // Text shown above the bar.
  valueLabel: string
  // Bar height relative to the tallest bar (0–1).
  totalRatio: number
  // Filled part of the bar relative to its own height (0–1).
  highlightRatio: number
  color: PaletteColorKey
  tooltip?: string
}

interface StackedBarChartProps {
  items: StackedBarChartItem[]
  height?: number
}

// Share of the plot height the tallest bar may take, leaving room for the value label above it.
const MAX_BAR_HEIGHT = 0.82

export const StackedBarChart = ({ items, height = 200 }: StackedBarChartProps) => (
  <Box>
    <Box
      sx={{
        display: 'flex',
        alignItems: 'flex-end',
        gap: 2,
        height,
        px: 1,
        borderBottom: 1,
        borderColor: 'divider',
      }}
    >
      {items.map((item) => (
        <Box
          key={item.key}
          sx={{ flex: 1, height: '100%', display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'flex-end' }}
        >
          <Typography
            variant="caption"
            sx={{ fontWeight: 'fontWeightBold', mb: 0.5, fontVariantNumeric: 'tabular-nums' }}
          >
            {item.valueLabel}
          </Typography>
          <Tooltip title={item.tooltip ?? ''} disableHoverListener={!item.tooltip}>
            <Box
              role="img"
              aria-label={item.tooltip ? `${item.label}: ${item.tooltip}` : `${item.label}: ${item.valueLabel}`}
              sx={{
                width: '100%',
                maxWidth: 48,
                minHeight: 4,
                height: `${item.totalRatio * MAX_BAR_HEIGHT * 100}%`,
                display: 'flex',
                alignItems: 'flex-end',
                overflow: 'hidden',
                borderRadius: (theme) => `${theme.spacing(0.75)} ${theme.spacing(0.75)} 0 0`,
                bgcolor: (theme) => alpha(theme.palette[item.color].main, 0.25),
              }}
            >
              <Box sx={{ width: '100%', height: `${item.highlightRatio * 100}%`, bgcolor: `${item.color}.main` }} />
            </Box>
          </Tooltip>
        </Box>
      ))}
    </Box>
    <Box sx={{ display: 'flex', gap: 2, px: 1, mt: 1 }}>
      {items.map((item) => (
        <Box key={item.key} sx={{ flex: 1, minWidth: 0, display: 'flex', justifyContent: 'center' }}>
          <StatusChip label={item.label} color={item.color} />
        </Box>
      ))}
    </Box>
  </Box>
)
