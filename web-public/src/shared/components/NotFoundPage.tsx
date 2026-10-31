import { useTranslation } from 'react-i18next'
import { createLink } from '@tanstack/react-router'
import { Button, Stack, Typography } from '@mui/material'
import SearchOffIcon from '@mui/icons-material/SearchOff'

import { useDocumentTitle } from '@/shared/hooks/useDocumentTitle'
import { whiteButtonSx } from '@/shared/styles/whiteButton'

const ButtonLink = createLink(Button)

// Also what /download/android shows in the dev server: only Caddy serves the APK there (plan-deploy.md, 8.3).
export const NotFoundPage = () => {
  const { t } = useTranslation()
  useDocumentTitle(t('layout.notFound.title'))

  return (
    <Stack spacing={2} sx={{ alignItems: 'center', textAlign: 'center', maxWidth: 480 }}>
      <SearchOffIcon sx={{ fontSize: 64, opacity: 0.9 }} />
      <Typography variant="h4" component="h1" sx={{ fontWeight: 800 }}>
        {t('layout.notFound.title')}
      </Typography>
      <Typography sx={{ opacity: 0.9 }}>{t('layout.notFound.message')}</Typography>
      <ButtonLink to="/" variant="contained" disableElevation sx={[{ mt: 1 }, whiteButtonSx]}>
        {t('layout.notFound.backHome')}
      </ButtonLink>
    </Stack>
  )
}
