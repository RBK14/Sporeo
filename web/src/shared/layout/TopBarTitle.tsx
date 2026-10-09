import { useTranslation } from 'react-i18next'
import { createLink, useMatches } from '@tanstack/react-router'
import { Breadcrumbs, Link, Typography } from '@mui/material'

const BreadcrumbLink = createLink(Link)

// Title of the deepest matched route; its titled ancestors (e.g. Leagues for a league detail page) become breadcrumbs.
export const TopBarTitle = () => {
  const { t } = useTranslation()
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

  if (titledMatches.length <= 1) {
    return title
  }

  return (
    <Breadcrumbs sx={{ minWidth: 0, '& .MuiBreadcrumbs-ol': { flexWrap: 'nowrap' } }}>
      {titledMatches.slice(0, -1).map(({ id, pathname, titleKey }) => (
        <BreadcrumbLink key={id} to={pathname} underline="hover" sx={{ color: 'text.secondary', fontWeight: 'fontWeightMedium' }}>
          {t(titleKey)}
        </BreadcrumbLink>
      ))}
      {title}
    </Breadcrumbs>
  )
}
