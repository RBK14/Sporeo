// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { createLink, useLocation, useMatches } from '@tanstack/react-router'
import { Box, Breadcrumbs, Link, Typography } from '@mui/material'

import { useLayoutStore } from './layoutStore'

const BreadcrumbLink = createLink(Link)

// Title of the deepest matched route; its titled ancestors (e.g. Leagues for a league detail page) become breadcrumbs.
// A page may replace the title with loaded data via usePageTitle; the optional subtitle below it is set via
// usePageSubtitle.
export const TopBarTitle = () => {
  const { t } = useTranslation()
  const pathname = useLocation({ select: (location) => location.pathname })
  // Texts of the previous page are ignored while its cleanup has not cleared them yet.
  const pageTitle = useLayoutStore((state) => (state.pageTitle?.pathname === pathname ? state.pageTitle.text : undefined))
  const subtitle = useLayoutStore((state) =>
    state.pageSubtitle?.pathname === pathname ? state.pageSubtitle.text : undefined,
  )
  const titledMatches = useMatches({
    select: (matches) =>
      matches.flatMap(({ id, pathname, staticData }) =>
        staticData.titleKey ? [{ id, pathname, titleKey: staticData.titleKey }] : [],
      ),
  })

  // Only an unmatched URL has no titled route – it renders the root's not-found page.
  const current = titledMatches.at(-1)
  const titleText = pageTitle ?? t(current?.titleKey ?? 'layout.notFound.title')

  const title = (
    <Typography
      variant="h6"
      component="h1"
      noWrap
      title={titleText}
      sx={{
        fontWeight: 'fontWeightBold',
        fontSize: '1.125rem',
        letterSpacing: '-0.015em',
        color: 'text.primary',
        minWidth: 0,
      }}
    >
      {titleText}
    </Typography>
  )

  return (
    <Box sx={{ display: 'flex', flexDirection: 'column', minWidth: 0 }}>
      {titledMatches.length <= 1 ? (
        title
      ) : (
        // The current page (e.g. a long fixture name) is the one truncated; the parent links keep their width.
        <Breadcrumbs
          sx={{
            minWidth: 0,
            '& .MuiBreadcrumbs-ol': { flexWrap: 'nowrap' },
            '& .MuiBreadcrumbs-li': { flexShrink: 0 },
            '& .MuiBreadcrumbs-li:last-of-type': { flexShrink: 1, minWidth: 0 },
          }}
        >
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
