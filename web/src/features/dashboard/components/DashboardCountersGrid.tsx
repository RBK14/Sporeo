import { useTranslation } from 'react-i18next'
import { type LinkOptions, linkOptions } from '@tanstack/react-router'
import { Box } from '@mui/material'
import { type SvgIconComponent } from '@mui/icons-material'
import DateRangeIcon from '@mui/icons-material/DateRange'
import EmojiEventsIcon from '@mui/icons-material/EmojiEvents'
import EventBusyIcon from '@mui/icons-material/EventBusy'
import EventIcon from '@mui/icons-material/Event'
import LockIcon from '@mui/icons-material/Lock'
import SportsSoccerIcon from '@mui/icons-material/SportsSoccer'
import VisibilityIcon from '@mui/icons-material/Visibility'
import WrongLocationIcon from '@mui/icons-material/WrongLocation'

import { StatTile } from '@/shared/components/StatTile'
import { type PaletteColorKey } from '@/shared/themes'
import { formatNumber } from '@/shared/utils/formatters'

import { type DashboardCounters } from '../model/dashboard.types'

// Each tile links to the list of the records it counts, filtered where the list supports it.
const tiles = [
  { counter: 'fixtures', Icon: EventIcon, color: 'primary', link: linkOptions({ to: '/fixtures' }) },
  { counter: 'sports', Icon: SportsSoccerIcon, color: 'info', link: linkOptions({ to: '/sports' }) },
  { counter: 'leagues', Icon: EmojiEventsIcon, color: 'warning', link: linkOptions({ to: '/leagues' }) },
  { counter: 'seasons', Icon: DateRangeIcon, color: 'success', link: linkOptions({ to: '/seasons' }) },
  { counter: 'monitoredLeagues', Icon: VisibilityIcon, color: 'secondary', link: linkOptions({ to: '/catalog' }) },
  // TODO: Filter to the venues needing review once the venues page exists.
  { counter: 'venuesNeedingReview', Icon: WrongLocationIcon, color: 'error', link: linkOptions({ to: '/venues' }) },
  {
    counter: 'manuallyLockedFixtures',
    Icon: LockIcon,
    color: 'warning',
    // TODO: Filter to provider fixtures only once GET /admin/fixtures offers a sync state filter; until then
    // the list also shows manually edited local fixtures, which the counter skips.
    link: linkOptions({ to: '/fixtures', search: { manual: true } }),
    hint: 'manuallyLockedHint',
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
  hint?: 'manuallyLockedHint'
}[]

interface DashboardCountersGridProps {
  counters: DashboardCounters
}

export const DashboardCountersGrid = ({ counters }: DashboardCountersGridProps) => {
  const { t } = useTranslation()

  return (
    <Box
      sx={{
        display: 'grid',
        gridTemplateColumns: { xs: '1fr', sm: 'repeat(2, 1fr)', lg: 'repeat(4, 1fr)' },
        // Equal row heights even when a long label wraps.
        gridAutoRows: '1fr',
        gap: 2,
      }}
    >
      {tiles.map((tile) => {
        const { counter, Icon, color, link } = tile
        return (
          <StatTile
            key={counter}
            label={t(`dashboard.counters.${counter}`)}
            value={formatNumber(counters[counter])}
            icon={<Icon />}
            color={color}
            link={link}
            hint={'hint' in tile ? t(`dashboard.counters.${tile.hint}`) : undefined}
          />
        )
      })}
    </Box>
  )
}
