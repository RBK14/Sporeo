import { type ParseKeys } from 'i18next'
import { createRootRoute, createRoute, createRouter } from '@tanstack/react-router'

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

// TODO: Replace ComingSoonPage with the feature pages as they are built.
const eventsRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/events',
  component: ComingSoonPage,
  staticData: { titleKey: 'layout.nav.events' },
})

const sportsRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/sports',
  component: ComingSoonPage,
  staticData: { titleKey: 'layout.nav.sports' },
})

const leaguesRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/leagues',
  component: ComingSoonPage,
  staticData: { titleKey: 'layout.nav.leagues' },
})

const seasonsRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/seasons',
  component: ComingSoonPage,
  staticData: { titleKey: 'layout.nav.seasons' },
})

const venuesRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/venues',
  component: ComingSoonPage,
  staticData: { titleKey: 'layout.nav.venues' },
})

const catalogRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/catalog',
  component: ComingSoonPage,
  staticData: { titleKey: 'layout.pages.catalog' },
})

const settingsRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/settings',
  component: ComingSoonPage,
  staticData: { titleKey: 'layout.nav.settings' },
})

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
