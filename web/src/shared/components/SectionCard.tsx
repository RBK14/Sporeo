import { type ReactNode } from 'react'
import { Box, Paper, Typography } from '@mui/material'

interface SectionCardProps {
  title: ReactNode
  subtitle?: ReactNode
  children: ReactNode
}

export const SectionCard = ({ title, subtitle, children }: SectionCardProps) => (
  <Paper variant="outlined" component="section" sx={{ p: 2.5, borderRadius: 2, height: '100%' }}>
    <Typography variant="subtitle1" component="h2" sx={{ fontWeight: 'fontWeightBold' }}>
      {title}
    </Typography>
    {subtitle && (
      <Typography variant="caption" component="p" sx={{ color: 'text.disabled' }}>
        {subtitle}
      </Typography>
    )}
    <Box sx={{ mt: 2 }}>{children}</Box>
  </Paper>
)
