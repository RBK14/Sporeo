import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import { Box, Divider, Drawer, List, ListItemButton, ListItemIcon, ListItemText, Typography, alpha, useMediaQuery } from '@mui/material'
import { type Theme } from '@mui/material/styles'
import ChevronLeftIcon from '@mui/icons-material/ChevronLeft'
import ChevronRightIcon from '@mui/icons-material/ChevronRight'

import { AppLogo } from '@/shared/components/AppLogo'

import { SIDEBAR_MINI_WIDTH, SIDEBAR_WIDTH, TOPBAR_HEIGHT } from './layoutConstants'
import { useLayoutStore } from './layoutStore'
import { bottomNavItems, mainNavItems } from './navItems'
import { SideBarNavItem } from './SideBarNavItem'

const dividerSx = { borderColor: (theme: Theme) => alpha(theme.palette.common.white, 0.08) }

interface SideBarContentProps {
  isCollapsed: boolean
  // Desktop only – the mobile drawer is always expanded.
  onToggleCollapsed?: () => void
  onNavigate?: () => void
}

const SideBarContent = ({ isCollapsed, onToggleCollapsed, onNavigate }: SideBarContentProps) => {
  const { t } = useTranslation()

  return (
    <Box sx={{ display: 'flex', flexDirection: 'column', height: '100%', overflowX: 'hidden' }}>
      <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.5, flexShrink: 0, height: TOPBAR_HEIGHT, px: '18px' }}>
        <AppLogo />
        {!isCollapsed && (
          <Box sx={{ minWidth: 0 }}>
            <Typography
              noWrap
              sx={{ color: 'common.white', fontWeight: 800, fontSize: '1rem', lineHeight: 1.2, letterSpacing: '-0.01em' }}
            >
              Sporeo
            </Typography>
            <Typography
              noWrap
              sx={(theme) => ({ color: alpha(theme.palette.common.white, 0.4), fontSize: '0.6875rem' })}
            >
              {t('layout.adminPanel')}
            </Typography>
          </Box>
        )}
      </Box>

      <Divider sx={dividerSx} />

      <Box component="nav" aria-label={t('layout.mainNavigation')} sx={{ display: 'flex', flexDirection: 'column', flex: 1, minHeight: 0 }}>
        <Box sx={{ flex: 1, overflowY: 'auto', overflowX: 'hidden', pt: isCollapsed ? 1.5 : 0 }}>
          {!isCollapsed && (
            <Typography
              noWrap
              sx={(theme) => ({
                px: '26px',
                pt: 2.5,
                pb: 1,
                color: alpha(theme.palette.common.white, 0.35),
                fontSize: '0.6875rem',
                fontWeight: 'fontWeightBold',
                textTransform: 'uppercase',
                letterSpacing: '0.1em',
              })}
            >
              {t('layout.navigation')}
            </Typography>
          )}
          <List disablePadding>
            {mainNavItems.map((item) => (
              <SideBarNavItem key={item.to} item={item} isCollapsed={isCollapsed} onNavigate={onNavigate} />
            ))}
          </List>
        </Box>

        <Divider sx={dividerSx} />

        <List sx={{ py: 1 }}>
          {bottomNavItems.map((item) => (
            <SideBarNavItem key={item.to} item={item} isCollapsed={isCollapsed} onNavigate={onNavigate} />
          ))}
        </List>
      </Box>

      {onToggleCollapsed && (
        <>
          <Divider sx={dividerSx} />
          <ListItemButton
            onClick={onToggleCollapsed}
            aria-label={isCollapsed ? t('layout.expandSidebar') : t('layout.collapseSidebar')}
            sx={(theme) => ({
              flexGrow: 0,
              gap: 1.5,
              minHeight: 48,
              py: 0,
              px: '26px',
              color: alpha(theme.palette.common.white, 0.4),
              '&:hover': { bgcolor: alpha(theme.palette.common.white, 0.05), color: alpha(theme.palette.common.white, 0.9) },
            })}
          >
            <ListItemIcon sx={{ minWidth: 0, color: 'inherit' }}>
              {isCollapsed ? <ChevronRightIcon sx={{ fontSize: 20 }} /> : <ChevronLeftIcon sx={{ fontSize: 20 }} />}
            </ListItemIcon>
            {!isCollapsed && (
              <ListItemText
                primary={t('layout.collapseSidebar')}
                sx={{ my: 0 }}
                slotProps={{ primary: { noWrap: true, sx: { fontSize: '0.875rem', lineHeight: '20px' } } }}
              />
            )}
          </ListItemButton>
        </>
      )}
    </Box>
  )
}

const paperSx = { bgcolor: 'navigation.background', color: 'common.white', borderRight: 'none' }

export const SideBar = () => {
  const isDesktop = useMediaQuery((theme: Theme) => theme.breakpoints.up('md'), { noSsr: true })
  const isSidebarCollapsed = useLayoutStore((state) => state.isSidebarCollapsed)
  const toggleSidebarCollapsed = useLayoutStore((state) => state.toggleSidebarCollapsed)
  const isMobileNavOpen = useLayoutStore((state) => state.isMobileNavOpen)
  const setMobileNavOpen = useLayoutStore((state) => state.setMobileNavOpen)

  // The temporary drawer is not rendered on desktop – close it so it doesn't pop open again after resizing back.
  useEffect(() => {
    if (isDesktop) {
      setMobileNavOpen(false)
    }
  }, [isDesktop, setMobileNavOpen])

  if (!isDesktop) {
    return (
      <Drawer
        variant="temporary"
        open={isMobileNavOpen}
        onClose={() => setMobileNavOpen(false)}
        ModalProps={{ keepMounted: true }}
        slotProps={{ paper: { sx: { ...paperSx, width: SIDEBAR_WIDTH } } }}
      >
        <SideBarContent isCollapsed={false} onNavigate={() => setMobileNavOpen(false)} />
      </Drawer>
    )
  }

  const width = isSidebarCollapsed ? SIDEBAR_MINI_WIDTH : SIDEBAR_WIDTH

  return (
    <Drawer
      variant="permanent"
      sx={(theme) => ({
        width,
        flexShrink: 0,
        transition: theme.transitions.create('width', { duration: theme.transitions.duration.shorter }),
      })}
      slotProps={{
        paper: {
          sx: (theme: Theme) => ({
            ...paperSx,
            width,
            transition: theme.transitions.create('width', { duration: theme.transitions.duration.shorter }),
          }),
        },
      }}
    >
      <SideBarContent isCollapsed={isSidebarCollapsed} onToggleCollapsed={toggleSidebarCollapsed} />
    </Drawer>
  )
}
