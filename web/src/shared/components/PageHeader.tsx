import { type ReactNode } from 'react'
import { Box, Typography } from '@mui/material'

interface PageHeaderProps {
  title: ReactNode
  subtitle?: ReactNode
}

export const PageHeader = ({ title, subtitle }: PageHeaderProps) => (
  <Box component="header" sx={{ mb: 3 }}>
    <Typography variant="h5" component="h1" sx={{ fontWeight: 'fontWeightBold', letterSpacing: '-0.02em' }}>
      {title}
    </Typography>
    {subtitle && (
      <Typography variant="body2" sx={{ color: 'text.secondary', mt: 0.5 }}>
        {subtitle}
      </Typography>
    )}
  </Box>
)
