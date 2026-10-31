import { Outlet } from '@tanstack/react-router'
import { Box } from '@mui/material'

import { BrandBackground } from '@/shared/components/BrandBackground'

import { TopBar } from './TopBar'

// Frame of every page: the brand background, the top bar and the page centred in the space below.
export const PublicLayout = () => (
  <BrandBackground>
    <TopBar />
    <Box
      component="main"
      sx={{
        flex: 1,
        display: 'flex',
        flexDirection: 'column',
        alignItems: 'center',
        justifyContent: 'center',
        px: 2,
        py: { xs: 4, md: 8 },
      }}
    >
      <Outlet />
    </Box>
  </BrandBackground>
)
