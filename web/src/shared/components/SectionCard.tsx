import { type ReactNode } from 'react'
import { Box, Paper, Typography } from '@mui/material'

interface SectionCardProps {
  title: ReactNode
  subtitle?: ReactNode
  action?: ReactNode
  children: ReactNode
}

export const SectionCard = ({ title, subtitle, action, children }: SectionCardProps) => (
  <Paper variant="outlined" component="section" sx={{ p: 2.5, borderRadius: 2, height: '100%' }}>
    <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 2 }}>
      <Typography variant="subtitle1" component="h2" sx={{ fontWeight: 'fontWeightBold' }}>
        {title}
      </Typography>
      {action}
    </Box>
    {subtitle && (
      <Typography variant="caption" component="p" sx={{ color: 'text.disabled' }}>
        {subtitle}
      </Typography>
    )}
    <Box sx={{ mt: 2 }}>{children}</Box>
  </Paper>
)
