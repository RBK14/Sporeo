import { type PropsWithChildren } from 'react'
import { Box } from '@mui/material'

import background from '@/assets/brand/sporeo-background.jpg'

// Full-screen brand gradient – the light background of the mobile auth screens (mobile/assets/images).
// The primary colour shows while the image loads.
export const BrandBackground = ({ children }: PropsWithChildren) => (
  <Box
    sx={{
      minHeight: '100vh',
      display: 'flex',
      flexDirection: 'column',
      bgcolor: 'primary.main',
      backgroundImage: `url(${background})`,
      backgroundSize: 'cover',
      backgroundPosition: 'center',
      color: 'common.white',
    }}
  >
    {children}
  </Box>
)
