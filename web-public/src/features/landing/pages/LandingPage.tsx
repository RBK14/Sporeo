import { useTranslation } from 'react-i18next'
import { createLink } from '@tanstack/react-router'
import { Box, Button, Stack, Typography } from '@mui/material'
import DownloadIcon from '@mui/icons-material/Download'
import FavoriteBorderIcon from '@mui/icons-material/FavoriteBorder'
import MapOutlinedIcon from '@mui/icons-material/MapOutlined'
import NotificationsActiveOutlinedIcon from '@mui/icons-material/NotificationsActiveOutlined'

import logoMark from '@/assets/brand/sporeo-icon-white.png'
import { useDocumentTitle } from '@/shared/hooks/useDocumentTitle'
import { whiteButtonSx } from '@/shared/styles/whiteButton'

import { FeatureTile } from '../components/FeatureTile'

const ButtonLink = createLink(Button)

const FEATURES = [
  { id: 'nearby', icon: MapOutlinedIcon },
  { id: 'favourites', icon: FavoriteBorderIcon },
  { id: 'notifications', icon: NotificationsActiveOutlinedIcon },
] as const

export const LandingPage = () => {
  const { t } = useTranslation()
  useDocumentTitle()

  return (
    <Stack spacing={{ xs: 6, md: 8 }} sx={{ alignItems: 'center', width: '100%', maxWidth: 960 }}>
      <Stack spacing={3} sx={{ alignItems: 'center', textAlign: 'center' }}>
        <Box component="img" src={logoMark} alt="Sporeo" sx={{ height: { xs: 96, md: 128 }, width: 'auto' }} />
        <Typography
          variant="h3"
          component="h1"
          sx={{ fontWeight: 800, fontSize: { xs: '2rem', md: '3rem' }, maxWidth: 720 }}
        >
          {t('landing.headline')}
        </Typography>
        <Typography variant="h6" component="p" sx={{ fontWeight: 'fontWeightRegular', opacity: 0.9, maxWidth: 640 }}>
          {t('landing.description')}
        </Typography>
        <ButtonLink
          to="/download"
          variant="contained"
          size="large"
          disableElevation
          startIcon={<DownloadIcon />}
          sx={[{ px: 4 }, whiteButtonSx]}
        >
          {t('landing.cta')}
        </ButtonLink>
      </Stack>

      <Box
        component="ul"
        sx={{
          display: 'grid',
          gridTemplateColumns: { xs: '1fr', md: 'repeat(3, 1fr)' },
          gap: 3,
          width: '100%',
          m: 0,
          p: 0,
          listStyle: 'none',
        }}
      >
        {FEATURES.map(({ id, icon }, index) => (
          <li key={id}>
            <FeatureTile
              icon={icon}
              title={t(`landing.features.${id}.title`)}
              description={t(`landing.features.${id}.description`)}
              tone={index / (FEATURES.length - 1)}
            />
          </li>
        ))}
      </Box>
    </Stack>
  )
}
