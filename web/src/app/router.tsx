import { type ParseKeys } from 'i18next'
import { createRootRoute, createRoute, createRouter, stripSearchParams } from '@tanstack/react-router'

import { catalogSearchDefaults, catalogSearchSchema } from '@/features/catalogs/model/catalogSearch'
import { CatalogPage } from '@/features/catalogs/pages/CatalogPage'
import { DashboardPage } from '@/features/dashboard/pages/DashboardPage'
import { ComingSoonPage } from '@/shared/components/ComingSoonPage'
import { NotFoundPage } from '@/shared/components/NotFoundPage'
import { AppLayout } from '@/shared/layout/AppLayout'

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router
  }

  interface StaticDataRouteOption {
    // i18n key of the page title shown in the TopBar (and as a breadcrumb on child pages).
    titleKey?: ParseKeys
  }
}

const rootRoute = createRootRoute({ component: AppLayout, notFoundComponent: NotFoundPage })

const dashboardRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  component: DashboardPage,
  staticData: { titleKey: 'layout.nav.dashboard' },
})

const catalogRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/catalog',
  component: CatalogPage,
  validateSearch: catalogSearchSchema,
  // Default paging is left out of the URL.
  search: { middlewares: [stripSearchParams(catalogSearchDefaults)] },
  staticData: { titleKey: 'layout.pages.catalog' },
})

// TODO: Replace ComingSoonPage with the feature pages as they are built.
const createPlaceholderRoute = <TPath extends string>(path: TPath, titleKey: ParseKeys) =>
  createRoute({ getParentRoute: () => rootRoute, path, component: ComingSoonPage, staticData: { titleKey } })

const eventsRoute = createPlaceholderRoute('/events', 'layout.nav.events')
const sportsRoute = createPlaceholderRoute('/sports', 'layout.nav.sports')
const leaguesRoute = createPlaceholderRoute('/leagues', 'layout.nav.leagues')
const seasonsRoute = createPlaceholderRoute('/seasons', 'layout.nav.seasons')
const venuesRoute = createPlaceholderRoute('/venues', 'layout.nav.venues')
const settingsRoute = createPlaceholderRoute('/settings', 'layout.nav.settings')

const routeTree = rootRoute.addChildren([
  dashboardRoute,
  eventsRoute,
  sportsRoute,
  leaguesRoute,
  seasonsRoute,
  venuesRoute,
  catalogRoute,
  settingsRoute,
])

export const router = createRouter({ routeTree })
