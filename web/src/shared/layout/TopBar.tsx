import { useTranslation } from 'react-i18next'
import { AppBar, Avatar, Box, IconButton, Toolbar, Tooltip, Typography } from '@mui/material'
import LogoutIcon from '@mui/icons-material/Logout'
import MenuIcon from '@mui/icons-material/Menu'

import { useAuthStore } from '@/features/auth/stores/authStore'

import { TOPBAR_HEIGHT } from './layoutConstants'
import { useLayoutStore } from './layoutStore'
import { TopBarTitle } from './TopBarTitle'

export const TopBar = () => {
  const { t } = useTranslation()
  const setMobileNavOpen = useLayoutStore((state) => state.setMobileNavOpen)
  const clearAccessToken = useAuthStore((state) => state.clearAccessToken)

  // TODO: Show the signed-in user's name and e-mail once Identity is available.
  const userName = t('layout.user.placeholderName')

  return (
    <AppBar
      position="static"
      elevation={0}
      sx={{ bgcolor: 'background.paper', color: 'text.primary', borderBottom: 1, borderColor: 'divider' }}
    >
      <Toolbar sx={{ minHeight: { xs: TOPBAR_HEIGHT }, gap: 1, px: { xs: 2, md: 3 } }}>
        <IconButton
          edge="start"
          onClick={() => setMobileNavOpen(true)}
          aria-label={t('layout.openNavigation')}
          sx={{ display: { md: 'none' }, color: 'text.secondary' }}
        >
          <MenuIcon />
        </IconButton>

        <Box sx={{ flex: 1, minWidth: 0 }}>
          <TopBarTitle />
        </Box>

        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.5, flexShrink: 0 }}>
          <Typography variant="body2" noWrap sx={{ color: 'text.secondary', display: { xs: 'none', sm: 'block' } }}>
            {userName}
          </Typography>
          <Avatar sx={{ width: 34, height: 34, bgcolor: 'primary.main', fontSize: '0.875rem', fontWeight: 'fontWeightBold' }}>
            {userName.charAt(0)}
          </Avatar>
          <Tooltip title={t('layout.logout')}>
            <IconButton
              // TODO: Redirect to sign-in once Identity is available.
              onClick={clearAccessToken}
              aria-label={t('layout.logout')}
              size="small"
              sx={{ color: 'text.disabled', '&:hover': { color: 'error.main' } }}
            >
              <LogoutIcon fontSize="small" />
            </IconButton>
          </Tooltip>
        </Box>
      </Toolbar>
    </AppBar>
  )
}
