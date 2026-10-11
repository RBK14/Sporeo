import { type ComponentType } from 'react'
import { type ParseKeys } from 'i18next'
import { type LinkOptions } from '@tanstack/react-router'
import { type SvgIconProps } from '@mui/material'
import CloudSyncIcon from '@mui/icons-material/CloudSync'
import DashboardIcon from '@mui/icons-material/Dashboard'
import DateRangeIcon from '@mui/icons-material/DateRange'
import EmojiEventsIcon from '@mui/icons-material/EmojiEvents'
import EventIcon from '@mui/icons-material/Event'
import PlaceIcon from '@mui/icons-material/Place'
import SettingsIcon from '@mui/icons-material/Settings'
import SportsSoccerIcon from '@mui/icons-material/SportsSoccer'

export interface NavItem {
  to: NonNullable<LinkOptions['to']>
  labelKey: ParseKeys
  icon: ComponentType<SvgIconProps>
}

export const mainNavItems = [
  { to: '/', labelKey: 'layout.nav.dashboard', icon: DashboardIcon },
  { to: '/fixtures', labelKey: 'layout.nav.fixtures', icon: EventIcon },
  { to: '/sports', labelKey: 'layout.nav.sports', icon: SportsSoccerIcon },
  { to: '/leagues', labelKey: 'layout.nav.leagues', icon: EmojiEventsIcon },
  { to: '/seasons', labelKey: 'layout.nav.seasons', icon: DateRangeIcon },
  { to: '/venues', labelKey: 'layout.nav.venues', icon: PlaceIcon },
  { to: '/catalog', labelKey: 'layout.nav.catalog', icon: CloudSyncIcon },
] as const satisfies readonly NavItem[]

// Pinned to the bottom of the sidebar, separated from the main navigation.
export const bottomNavItems = [
  { to: '/settings', labelKey: 'layout.nav.settings', icon: SettingsIcon },
] as const satisfies readonly NavItem[]
