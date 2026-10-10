import { useTranslation } from 'react-i18next'
import { createLink, useMatches } from '@tanstack/react-router'
import { Box, Breadcrumbs, Link, Typography } from '@mui/material'

import { useLayoutStore } from './layoutStore'

const BreadcrumbLink = createLink(Link)

// Title of the deepest matched route; its titled ancestors (e.g. Leagues for a league detail page) become breadcrumbs.
// The optional subtitle below it is set by the page via usePageSubtitle.
export const TopBarTitle = () => {
  const { t } = useTranslation()
  const subtitle = useLayoutStore((state) => state.pageSubtitle)
  const titledMatches = useMatches({
    select: (matches) =>
      matches.flatMap(({ id, pathname, staticData }) =>
        staticData.titleKey ? [{ id, pathname, titleKey: staticData.titleKey }] : [],
      ),
  })

  // Only an unmatched URL has no titled route – it renders the root's not-found page.
  const current = titledMatches.at(-1)
  const titleKey = current?.titleKey ?? 'layout.notFound.title'

  const title = (
    <Typography
      variant="h6"
      component="h1"
      noWrap
      sx={{ fontWeight: 'fontWeightBold', fontSize: '1.125rem', letterSpacing: '-0.015em', color: 'text.primary' }}
    >
      {t(titleKey)}
    </Typography>
  )

  return (
    <Box sx={{ display: 'flex', flexDirection: 'column', minWidth: 0 }}>
      {titledMatches.length <= 1 ? (
        title
      ) : (
        <Breadcrumbs sx={{ minWidth: 0, '& .MuiBreadcrumbs-ol': { flexWrap: 'nowrap' } }}>
          {titledMatches.slice(0, -1).map(({ id, pathname, titleKey }) => (
            <BreadcrumbLink key={id} to={pathname} underline="hover" sx={{ color: 'text.secondary', fontWeight: 'fontWeightMedium' }}>
              {t(titleKey)}
            </BreadcrumbLink>
          ))}
          {title}
        </Breadcrumbs>
      )}
      {subtitle && (
        <Typography variant="caption" component="p" noWrap title={subtitle} sx={{ color: 'text.secondary' }}>
          {subtitle}
        </Typography>
      )}
    </Box>
  )
}
