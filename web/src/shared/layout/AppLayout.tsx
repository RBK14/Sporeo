import { Outlet } from '@tanstack/react-router'
import { Box } from '@mui/material'

import { SideBar } from './SideBar'
import { TopBar } from './TopBar'

export const AppLayout = () => (
  <Box sx={{ display: 'flex', height: '100vh', overflow: 'hidden' }}>
    <SideBar />
    <Box sx={{ display: 'flex', flexDirection: 'column', flex: 1, minWidth: 0 }}>
      <TopBar />
      <Box component="main" sx={{ flex: 1, overflow: 'auto', p: { xs: 2, md: 3 }, bgcolor: 'background.default' }}>
        <Outlet />
      </Box>
    </Box>
  </Box>
)
