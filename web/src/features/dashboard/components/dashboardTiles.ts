import { type SvgIconComponent } from '@mui/icons-material'
import DateRangeIcon from '@mui/icons-material/DateRange'
import EmojiEventsIcon from '@mui/icons-material/EmojiEvents'
import EventBusyIcon from '@mui/icons-material/EventBusy'
import EventIcon from '@mui/icons-material/Event'
import LockIcon from '@mui/icons-material/Lock'
import SportsSoccerIcon from '@mui/icons-material/SportsSoccer'
import VisibilityIcon from '@mui/icons-material/Visibility'
import WrongLocationIcon from '@mui/icons-material/WrongLocation'

import { type PaletteColorKey } from '@/shared/themes'

import { type DashboardCounters } from '../model/dashboard.types'

// Upcoming fixtures are not shown as a tile – they are part of the fixtures-by-sport chart.
export type DashboardTileCounter = Exclude<keyof DashboardCounters, 'upcomingFixtures'>

export interface DashboardTileConfig {
  counter: DashboardTileCounter
  Icon: SvgIconComponent
  color: PaletteColorKey
}

export const dashboardTiles: readonly DashboardTileConfig[] = [
  { counter: 'fixtures', Icon: EventIcon, color: 'primary' },
  { counter: 'sports', Icon: SportsSoccerIcon, color: 'info' },
  { counter: 'leagues', Icon: EmojiEventsIcon, color: 'warning' },
  { counter: 'seasons', Icon: DateRangeIcon, color: 'success' },
  { counter: 'monitoredLeagues', Icon: VisibilityIcon, color: 'secondary' },
  { counter: 'venuesNeedingReview', Icon: WrongLocationIcon, color: 'error' },
  { counter: 'manuallyLockedFixtures', Icon: LockIcon, color: 'warning' },
  { counter: 'postponedOrCancelledFixtures', Icon: EventBusyIcon, color: 'error' },
]
