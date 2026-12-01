// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { Box, Tooltip, Typography } from '@mui/material'

export interface HorizontalBarChartItem {
  key: string
  label: string
  // Text shown at the end of the row.
  valueLabel: string
  // Bar length relative to the longest bar (0–1).
  ratio: number
  tooltip?: string
}

interface HorizontalBarChartProps {
  // Rendered in the given order – sort them in the view model.
  items: HorizontalBarChartItem[]
  // More rows scroll inside the chart, so a long list does not stretch its card.
  maxVisibleRows?: number
}

const ROW_HEIGHT = 32

// One row per item, so it stays readable with many items and long labels. A single series needs a single
// color; the value is shown as text, so the bar itself is decorative.
export const HorizontalBarChart = ({ items, maxVisibleRows = 10 }: HorizontalBarChartProps) => (
  <Box
    component="ul"
    sx={{ listStyle: 'none', m: 0, p: 0, maxHeight: maxVisibleRows * ROW_HEIGHT, overflowY: 'auto' }}
  >
    {items.map((item) => (
      <Tooltip key={item.key} title={item.tooltip ?? ''} disableHoverListener={!item.tooltip} placement="top">
        <Box
          component="li"
          aria-label={`${item.label}: ${item.valueLabel}`}
          sx={{
            height: ROW_HEIGHT,
            px: 1,
            borderRadius: 1,
            display: 'flex',
            alignItems: 'center',
            gap: 1.5,
            '&:hover': { bgcolor: 'action.hover' },
          }}
        >
          <Typography variant="body2" noWrap title={item.label} sx={{ flex: '0 0 35%', minWidth: 0 }}>
            {item.label}
          </Typography>
          <Box aria-hidden sx={{ flex: 1, height: 12, borderRadius: 1, bgcolor: 'background.default' }}>
            <Box
              sx={{
                height: '100%',
                width: `${item.ratio * 100}%`,
                minWidth: item.ratio > 0 ? 2 : 0,
                borderRadius: 1,
                bgcolor: 'primary.main',
              }}
            />
          </Box>
          <Typography
            variant="body2"
            aria-hidden
            sx={{ flexShrink: 0, minWidth: 40, textAlign: 'right', fontWeight: 'fontWeightBold', fontVariantNumeric: 'tabular-nums' }}
          >
            {item.valueLabel}
          </Typography>
        </Box>
      </Tooltip>
    ))}
  </Box>
)
