import { useTranslation } from 'react-i18next'
import { Paper, Typography } from '@mui/material'
import ConstructionIcon from '@mui/icons-material/Construction'

// Placeholder for sections that already have a route and a nav entry but no page yet.
export const ComingSoonPage = () => {
  const { t } = useTranslation()

  return (
    <Paper
      variant="outlined"
      sx={{
        display: 'flex',
        flexDirection: 'column',
        alignItems: 'center',
        gap: 1,
        py: 8,
        px: 3,
        borderRadius: 2,
        textAlign: 'center',
      }}
    >
      <ConstructionIcon sx={{ fontSize: 40, color: 'text.disabled' }} aria-hidden />
      <Typography variant="h6" component="h1" sx={{ fontWeight: 'fontWeightBold' }}>
        {t('layout.comingSoon.title')}
      </Typography>
      <Typography variant="body2" sx={{ color: 'text.secondary' }}>
        {t('layout.comingSoon.message')}
      </Typography>
    </Paper>
  )
}
