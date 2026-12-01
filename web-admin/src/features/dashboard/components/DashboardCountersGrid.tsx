// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { type LinkOptions, linkOptions } from '@tanstack/react-router'
import { Box } from '@mui/material'
import { type SvgIconComponent } from '@mui/icons-material'
import EmojiEventsIcon from '@mui/icons-material/EmojiEvents'
import EventBusyIcon from '@mui/icons-material/EventBusy'
import EventIcon from '@mui/icons-material/Event'
import LockIcon from '@mui/icons-material/Lock'
import SportsSoccerIcon from '@mui/icons-material/SportsSoccer'
import VisibilityIcon from '@mui/icons-material/Visibility'
import WrongLocationIcon from '@mui/icons-material/WrongLocation'

import { NEEDS_REVIEW_STATUSES } from '@/features/venues/model/venuesSearch'
import { StatTile } from '@/shared/components/StatTile'
import { type PaletteColorKey } from '@/shared/themes'
import { formatNumber } from '@/shared/utils/formatters'

import { type DashboardCounters } from '../model/dashboard.types'

// Each tile links to the list of the records it counts, filtered where the list supports it.
const tiles = [
  { counter: 'fixtures', Icon: EventIcon, color: 'primary', link: linkOptions({ to: '/fixtures' }) },
  { counter: 'sports', Icon: SportsSoccerIcon, color: 'info', link: linkOptions({ to: '/sports' }) },
  { counter: 'leagues', Icon: EmojiEventsIcon, color: 'warning', link: linkOptions({ to: '/leagues' }) },
  { counter: 'monitoredLeagues', Icon: VisibilityIcon, color: 'secondary', link: linkOptions({ to: '/catalog' }) },
  {
    counter: 'venuesNeedingReview',
    Icon: WrongLocationIcon,
    color: 'error',
    link: linkOptions({ to: '/venues', search: { geocoding: [...NEEDS_REVIEW_STATUSES] } }),
  },
  {
    counter: 'manuallyLockedFixtures',
    Icon: LockIcon,
    color: 'warning',
    link: linkOptions({ to: '/fixtures', search: { syncStates: ['ManuallyLocked'] } }),
  },
  {
    counter: 'postponedOrCancelledFixtures',
    Icon: EventBusyIcon,
    color: 'error',
    link: linkOptions({ to: '/fixtures', search: { statuses: ['Postponed', 'Cancelled'] } }),
  },
] as const satisfies readonly {
  counter: keyof DashboardCounters
  Icon: SvgIconComponent
  color: PaletteColorKey
  link: LinkOptions
}[]

// Tiles per row at each breakpoint.
const columnsByBreakpoint = { xs: 1, sm: 2, lg: 4 } as const

// The grid has two tracks per tile, so an incomplete last row can be centered by shifting its first tile by half
// the free space (one track per missing tile).
const tileGridColumn = (index: number) =>
  Object.fromEntries(
    Object.entries(columnsByBreakpoint).map(([breakpoint, columns]) => {
      const lastRowStart = tiles.length - (tiles.length % columns)
      const isFirstOfIncompleteLastRow = index === lastRowStart && tiles.length % columns !== 0
      const missingTiles = columns - (tiles.length % columns)

      return [breakpoint, isFirstOfIncompleteLastRow ? `${missingTiles + 1} / span 2` : 'span 2']
    }),
  )

interface DashboardCountersGridProps {
  counters: DashboardCounters
}

export const DashboardCountersGrid = ({ counters }: DashboardCountersGridProps) => {
  const { t } = useTranslation()

  return (
    <Box
      sx={{
        display: 'grid',
        gridTemplateColumns: Object.fromEntries(
          Object.entries(columnsByBreakpoint).map(([breakpoint, columns]) => [breakpoint, `repeat(${columns * 2}, 1fr)`]),
        ),
        // Equal row heights even when a long label wraps.
        gridAutoRows: '1fr',
        gap: 2,
      }}
    >
      {tiles.map(({ counter, Icon, color, link }, index) => (
        <Box key={counter} sx={{ gridColumn: tileGridColumn(index) }}>
          <StatTile
            label={t(`dashboard.counters.${counter}`)}
            value={formatNumber(counters[counter])}
            icon={<Icon />}
            color={color}
            link={link}
          />
        </Box>
      ))}
    </Box>
  )
}
