import { useTranslation } from 'react-i18next'
import { Box, Stack, Typography } from '@mui/material'
import AndroidIcon from '@mui/icons-material/Android'
import AppleIcon from '@mui/icons-material/Apple'

import { useDocumentTitle } from '@/shared/hooks/useDocumentTitle'

import { PlatformCard } from '../components/PlatformCard'
import { ANDROID_DOWNLOAD_URL } from '../model/downloadLinks'

export const DownloadPage = () => {
  const { t } = useTranslation()
  useDocumentTitle(t('download.documentTitle'))

  return (
    <Stack spacing={5} sx={{ alignItems: 'center', width: '100%' }}>
      <Stack spacing={1} sx={{ alignItems: 'center', textAlign: 'center' }}>
        <Typography variant="h4" component="h1" sx={{ fontWeight: 800 }}>
          {t('download.title')}
        </Typography>
        <Typography variant="h6" component="p" sx={{ fontWeight: 'fontWeightRegular', opacity: 0.9 }}>
          {t('download.subtitle')}
        </Typography>
      </Stack>

      <Box
        sx={{
          display: 'grid',
          gridTemplateColumns: { xs: '1fr', sm: 'repeat(2, 240px)' },
          gap: 3,
          width: { xs: '100%', sm: 'auto' },
          maxWidth: { xs: 320, sm: 'none' },
        }}
      >
        <PlatformCard icon={AndroidIcon} name={t('download.android')} href={ANDROID_DOWNLOAD_URL} />
        <PlatformCard icon={AppleIcon} name={t('download.ios')} />
      </Box>
    </Stack>
  )
}
