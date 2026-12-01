// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import {
  AppBar,
  Avatar,
  Box,
  IconButton,
  ListItemIcon,
  ListItemText,
  Menu,
  MenuItem,
  Toolbar,
  Tooltip,
  Typography,
} from '@mui/material'
import DevicesIcon from '@mui/icons-material/Devices'
import LogoutIcon from '@mui/icons-material/Logout'
import MenuIcon from '@mui/icons-material/Menu'

import { useSignOutEverywhere } from '@/features/auth/model/useSignOutEverywhere'
import { signOut } from '@/features/auth/session/authSession'
import { useAuthStore } from '@/features/auth/stores/authStore'
import { ConfirmDialog } from '@/shared/components/ConfirmDialog'

import { TOPBAR_HEIGHT } from './layoutConstants'
import { useLayoutStore } from './layoutStore'
import { TopBarTitle } from './TopBarTitle'

export const TopBar = () => {
  const { t } = useTranslation()
  const setMobileNavOpen = useLayoutStore((state) => state.setMobileNavOpen)
  // The panel is rendered only with a session, so the user is known.
  const email = useAuthStore((state) => state.user?.email ?? '')
  const signOutEverywhere = useSignOutEverywhere()
  const [menuAnchor, setMenuAnchor] = useState<HTMLElement | null>(null)
  const [isSignOutEverywhereOpen, setSignOutEverywhereOpen] = useState(false)

  const openSignOutEverywhere = () => {
    setMenuAnchor(null)
    signOutEverywhere.reset()
    setSignOutEverywhereOpen(true)
  }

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
            {email}
          </Typography>
          <Tooltip title={t('layout.user.menu')}>
            <IconButton
              onClick={(event) => setMenuAnchor(event.currentTarget)}
              aria-label={t('layout.user.menu')}
              aria-haspopup="menu"
              size="small"
            >
              <Avatar
                sx={{ width: 34, height: 34, bgcolor: 'primary.main', fontSize: '0.875rem', fontWeight: 'fontWeightBold' }}
              >
                {email.charAt(0).toUpperCase()}
              </Avatar>
            </IconButton>
          </Tooltip>
        </Box>

        <Menu
          anchorEl={menuAnchor}
          open={menuAnchor !== null}
          onClose={() => setMenuAnchor(null)}
          anchorOrigin={{ vertical: 'bottom', horizontal: 'right' }}
          transformOrigin={{ vertical: 'top', horizontal: 'right' }}
        >
          <MenuItem onClick={signOut}>
            <ListItemIcon>
              <LogoutIcon fontSize="small" />
            </ListItemIcon>
            <ListItemText>{t('layout.logout')}</ListItemText>
          </MenuItem>
          <MenuItem onClick={openSignOutEverywhere}>
            <ListItemIcon>
              <DevicesIcon fontSize="small" />
            </ListItemIcon>
            <ListItemText>{t('layout.user.signOutEverywhere')}</ListItemText>
          </MenuItem>
        </Menu>
      </Toolbar>

      {isSignOutEverywhereOpen && (
        <ConfirmDialog
          title={t('layout.user.signOutEverywhereDialog.title')}
          message={t('layout.user.signOutEverywhereDialog.message')}
          note={t('layout.user.signOutEverywhereDialog.note')}
          color="warning"
          errorMessage={signOutEverywhere.isFailed ? t('layout.user.signOutEverywhereDialog.error') : undefined}
          backLabel={t('layout.user.signOutEverywhereDialog.back')}
          confirmLabel={t('layout.user.signOutEverywhereDialog.confirm')}
          isPending={signOutEverywhere.isPending}
          onClose={() => setSignOutEverywhereOpen(false)}
          onConfirm={signOutEverywhere.signOutEverywhere}
        />
      )}
    </AppBar>
  )
}
