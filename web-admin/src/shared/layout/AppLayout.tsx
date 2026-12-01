// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ReactNode } from 'react'
import { Outlet } from '@tanstack/react-router'
import { Box } from '@mui/material'

import { SideBar } from './SideBar'
import { TopBar } from './TopBar'

interface AppLayoutProps {
  // Rendered instead of the child route – the not-found page has no route of its own.
  children?: ReactNode
}

export const AppLayout = ({ children }: AppLayoutProps) => (
  <Box sx={{ display: 'flex', height: '100vh', overflow: 'hidden' }}>
    <SideBar />
    <Box sx={{ display: 'flex', flexDirection: 'column', flex: 1, minWidth: 0 }}>
      <TopBar />
      <Box component="main" sx={{ flex: 1, overflow: 'auto', p: { xs: 2, md: 3 }, bgcolor: 'background.default' }}>
        {children ?? <Outlet />}
      </Box>
    </Box>
  </Box>
)
