import { useTranslation } from 'react-i18next'
import { createLink } from '@tanstack/react-router'
import { AppBar, Box, Button, Link, Toolbar, Typography } from '@mui/material'
import { alpha, type Theme } from '@mui/material/styles'

import logoMark from '@/assets/brand/sporeo-icon-white.png'
import { LanguageSwitcher } from '@/shared/components/LanguageSwitcher'

const BrandLink = createLink(Link)
const NavLink = createLink(Button)

export const TopBar = () => {
  const { t } = useTranslation()

  return (
    <AppBar position="static" elevation={0} color="transparent" sx={{ color: 'common.white' }}>
      <Toolbar sx={{ gap: { xs: 1, sm: 2 }, px: { xs: 2, md: 4 } }}>
        <BrandLink
          to="/"
          underline="none"
          color="inherit"
          aria-label={t('layout.home')}
          sx={{ display: 'flex', alignItems: 'center', gap: 1, mr: 'auto' }}
        >
          <Box component="img" src={logoMark} alt="" sx={{ height: 32, width: 'auto', display: 'block' }} />
          <Typography
            component="span"
            variant="h6"
            sx={{ fontWeight: 'fontWeightBold', display: { xs: 'none', sm: 'inline' } }}
          >
            Sporeo
          </Typography>
        </BrandLink>

        <Box component="nav" aria-label={t('layout.nav.label')} sx={{ display: 'flex', gap: 0.5 }}>
          <NavLink to="/" activeOptions={{ exact: true }} color="inherit" sx={navLinkSx}>
            {t('layout.nav.home')}
          </NavLink>
          {/* Exact, so /download/android (the 404 page in the dev server) does not mark it. */}
          <NavLink to="/download" activeOptions={{ exact: true }} color="inherit" sx={navLinkSx}>
            {t('layout.nav.download')}
          </NavLink>
        </Box>

        <LanguageSwitcher />
      </Toolbar>
    </AppBar>
  )
}

// The link of the current page (data-status set by the router) gets a light tint.
const navLinkSx = (theme: Theme) => ({
  fontWeight: theme.typography.fontWeightBold,
  '&[data-status="active"]': { bgcolor: alpha(theme.palette.common.white, 0.2) },
})
