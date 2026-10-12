import { type ParseKeys } from 'i18next'
import { createRootRoute, createRoute, createRouter, stripSearchParams } from '@tanstack/react-router'

import { catalogSearchDefaults, catalogSearchSchema } from '@/features/catalogs/model/catalogSearch'
import { CatalogPage } from '@/features/catalogs/pages/CatalogPage'
import { DashboardPage } from '@/features/dashboard/pages/DashboardPage'
import { fixturesSearchDefaults, fixturesSearchSchema } from '@/features/fixtures/model/fixturesSearch'
import { FixtureDetailsPage } from '@/features/fixtures/pages/FixtureDetailsPage'
import { FixturesPage } from '@/features/fixtures/pages/FixturesPage'
import { leaguesSearchDefaults, leaguesSearchSchema } from '@/features/leagues/model/leaguesSearch'
import { LeagueDetailsPage } from '@/features/leagues/pages/LeagueDetailsPage'
import { LeaguesPage } from '@/features/leagues/pages/LeaguesPage'
import { sportDetailsSearchDefaults, sportDetailsSearchSchema } from '@/features/sports/model/sportDetailsSearch'
import { sportsSearchDefaults, sportsSearchSchema } from '@/features/sports/model/sportsSearch'
import { SportDetailsPage } from '@/features/sports/pages/SportDetailsPage'
import { SportsPage } from '@/features/sports/pages/SportsPage'
import { venuesSearchDefaults, venuesSearchSchema } from '@/features/venues/model/venuesSearch'
import { VenueDetailsPage } from '@/features/venues/pages/VenueDetailsPage'
import { VenuesPage } from '@/features/venues/pages/VenuesPage'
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

// Layout route without a component (renders its child): gives the details page the "Fixtures" breadcrumb.
const fixturesRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/fixtures',
  staticData: { titleKey: 'layout.nav.fixtures' },
})

const fixturesIndexRoute = createRoute({
  getParentRoute: () => fixturesRoute,
  path: '/',
  component: FixturesPage,
  validateSearch: fixturesSearchSchema,
  // Default paging is left out of the URL.
  search: { middlewares: [stripSearchParams(fixturesSearchDefaults)] },
})

const fixtureDetailsRoute = createRoute({
  getParentRoute: () => fixturesRoute,
  path: '$fixtureId',
  component: FixtureDetailsPage,
  // Shown until the fixture is loaded – the page then replaces it with the fixture name.
  staticData: { titleKey: 'fixtures.details.title' },
})

// TODO: Replace ComingSoonPage with the feature pages as they are built.
const createPlaceholderRoute = <TPath extends string>(path: TPath, titleKey: ParseKeys) =>
  createRoute({ getParentRoute: () => rootRoute, path, component: ComingSoonPage, staticData: { titleKey } })

// Lists with a details page; each details page gets its list as the breadcrumb. There is no seasons page – seasons
// are managed on the details page of their league.
const sportsRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/sports',
  staticData: { titleKey: 'layout.nav.sports' },
})
const sportsIndexRoute = createRoute({
  getParentRoute: () => sportsRoute,
  path: '/',
  component: SportsPage,
  validateSearch: sportsSearchSchema,
  // Default paging is left out of the URL.
  search: { middlewares: [stripSearchParams(sportsSearchDefaults)] },
})
const sportDetailsRoute = createRoute({
  getParentRoute: () => sportsRoute,
  path: '$sportId',
  component: SportDetailsPage,
  validateSearch: sportDetailsSearchSchema,
  // The first page of the leagues card is left out of the URL.
  search: { middlewares: [stripSearchParams(sportDetailsSearchDefaults)] },
  // Shown until the sport is loaded – the page then replaces it with the sport name.
  staticData: { titleKey: 'sports.details.title' },
})

const leaguesRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/leagues',
  staticData: { titleKey: 'layout.nav.leagues' },
})
const leaguesIndexRoute = createRoute({
  getParentRoute: () => leaguesRoute,
  path: '/',
  component: LeaguesPage,
  validateSearch: leaguesSearchSchema,
  // Default paging is left out of the URL.
  search: { middlewares: [stripSearchParams(leaguesSearchDefaults)] },
})
const leagueDetailsRoute = createRoute({
  getParentRoute: () => leaguesRoute,
  path: '$leagueId',
  component: LeagueDetailsPage,
  // Shown until the league is loaded – the page then replaces it with the league name.
  staticData: { titleKey: 'leagues.details.title' },
})

const venuesRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/venues',
  staticData: { titleKey: 'layout.nav.venues' },
})
const venuesIndexRoute = createRoute({
  getParentRoute: () => venuesRoute,
  path: '/',
  component: VenuesPage,
  validateSearch: venuesSearchSchema,
  // Default paging is left out of the URL.
  search: { middlewares: [stripSearchParams(venuesSearchDefaults)] },
})
const venueDetailsRoute = createRoute({
  getParentRoute: () => venuesRoute,
  path: '$venueId',
  component: VenueDetailsPage,
  // Shown until the venue is loaded – the page then replaces it with the venue name.
  staticData: { titleKey: 'venues.details.title' },
})

const settingsRoute = createPlaceholderRoute('/settings', 'layout.nav.settings')

const routeTree = rootRoute.addChildren([
  dashboardRoute,
  fixturesRoute.addChildren([fixturesIndexRoute, fixtureDetailsRoute]),
  sportsRoute.addChildren([sportsIndexRoute, sportDetailsRoute]),
  leaguesRoute.addChildren([leaguesIndexRoute, leagueDetailsRoute]),
  venuesRoute.addChildren([venuesIndexRoute, venueDetailsRoute]),
  catalogRoute,
  settingsRoute,
])

export const router = createRouter({ routeTree })
