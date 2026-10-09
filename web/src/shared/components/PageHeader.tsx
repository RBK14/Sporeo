import { type ReactNode } from 'react'
import { Box, Typography } from '@mui/material'

interface PageHeaderProps {
  description?: ReactNode
  actions?: ReactNode
}

// Row above the page content. The page title itself is rendered only by the TopBar (the single h1).
export const PageHeader = ({ description, actions }: PageHeaderProps) => {
  if (!description && !actions) {
    return null
  }

  return (
    <Box
      component="header"
      sx={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap', gap: 2, mb: 3 }}
    >
      {description && (
        <Typography variant="body2" sx={{ color: 'text.secondary' }}>
          {description}
        </Typography>
      )}
      {actions && <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', ml: 'auto' }}>{actions}</Box>}
    </Box>
  )
}
