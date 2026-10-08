import { useTranslation } from 'react-i18next'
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

// Upcoming fixtures are not shown as a tile – they are part of the fixtures-by-sport chart.
const tiles = [
  { counter: 'fixtures', Icon: EventIcon, color: 'primary' },
  { counter: 'sports', Icon: SportsSoccerIcon, color: 'info' },
  { counter: 'leagues', Icon: EmojiEventsIcon, color: 'warning' },
  { counter: 'seasons', Icon: DateRangeIcon, color: 'success' },
  { counter: 'monitoredLeagues', Icon: VisibilityIcon, color: 'secondary' },
  { counter: 'venuesNeedingReview', Icon: WrongLocationIcon, color: 'error' },
  { counter: 'manuallyLockedFixtures', Icon: LockIcon, color: 'warning' },
  { counter: 'postponedOrCancelledFixtures', Icon: EventBusyIcon, color: 'error' },
] as const satisfies readonly {
  counter: Exclude<keyof DashboardCounters, 'upcomingFixtures'>
  Icon: SvgIconComponent
  color: PaletteColorKey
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
      {tiles.map(({ counter, Icon, color }) => (
        <StatTile
          key={counter}
          label={t(`dashboard.counters.${counter}`)}
          value={formatNumber(counters[counter])}
          icon={<Icon />}
          color={color}
        />
      ))}
    </Box>
  )
}
