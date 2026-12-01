// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { Outlet } from '@tanstack/react-router'
import { Box, Paper, Typography } from '@mui/material'

import { AppLogo } from '@/shared/components/AppLogo'

// Frame of the pages open without a session: sign-in and the pages the account e-mails link to.
export const AuthLayout = () => {
  const { t } = useTranslation()

  return (
    <Box
      component="main"
      sx={{
        minHeight: '100vh',
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'center',
        p: 2,
        bgcolor: 'background.default',
      }}
    >
      <Paper variant="outlined" sx={{ width: '100%', maxWidth: 420, p: { xs: 3, sm: 4 }, borderRadius: 3 }}>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.5, mb: 3 }}>
          <AppLogo size={40} />
          <Box>
            <Typography variant="subtitle1" sx={{ fontWeight: 'fontWeightBold', lineHeight: 1.2 }}>
              Sporeo
            </Typography>
            <Typography variant="caption" sx={{ color: 'text.secondary' }}>
              {t('layout.adminPanel')}
            </Typography>
          </Box>
        </Box>
        <Outlet />
      </Paper>
    </Box>
  )
}
