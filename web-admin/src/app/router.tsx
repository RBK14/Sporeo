// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ParseKeys } from 'i18next'
import { createRootRoute, createRoute, createRouter, redirect, stripSearchParams } from '@tanstack/react-router'
import { z } from 'zod'

import { AuthLayout } from '@/features/auth/components/AuthLayout'
import { NotFoundRoute } from '@/features/auth/components/NotFoundRoute'
import { SessionPendingState } from '@/features/auth/components/SessionPendingState'
import { emailLinkSearchSchema } from '@/features/auth/model/emailLink'
import { safeRedirect } from '@/features/auth/model/safeRedirect'
import { ConfirmEmailPage } from '@/features/auth/pages/ConfirmEmailPage'
import { ForgotPasswordPage } from '@/features/auth/pages/ForgotPasswordPage'
import { ResetPasswordPage } from '@/features/auth/pages/ResetPasswordPage'
import { SignInPage } from '@/features/auth/pages/SignInPage'
import { bootstrapSession } from '@/features/auth/session/authSession'
import { useAuthStore } from '@/features/auth/stores/authStore'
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

const rootRoute = createRootRoute({
  // Also for an unknown URL, so its not-found page knows whether to show the panel or the sign-in page.
  beforeLoad: () => bootstrapSession(),
  notFoundComponent: NotFoundRoute,
})

const isAuthenticated = () => useAuthStore.getState().status === 'authenticated'

// The pages open without a session: sign-in and the pages the account e-mails link to.
const publicRoute = createRoute({ getParentRoute: () => rootRoute, id: '_public', component: AuthLayout })

const signInRoute = createRoute({
  getParentRoute: () => publicRoute,
  path: '/login',
  // The page to return to after signing in; checked by safeRedirect before it is used.
  validateSearch: z.object({ redirect: z.string().optional().catch(undefined) }),
  // Also runs after a successful sign-in: the session change invalidates the router (see below).
  beforeLoad: async ({ search }) => {
    await bootstrapSession()

    if (isAuthenticated()) {
      redirect({ href: safeRedirect(search.redirect), replace: true, throw: true })
    }
  },
  component: SignInPage,
})

const forgotPasswordRoute = createRoute({
  getParentRoute: () => publicRoute,
  path: '/forgot-password',
  component: ForgotPasswordPage,
})

// Open with or without a session: the links reach every account, not only administrators.
const resetPasswordRoute = createRoute({
  getParentRoute: () => publicRoute,
  path: '/reset-password',
  validateSearch: emailLinkSearchSchema,
  component: ResetPasswordPage,
})

const confirmEmailRoute = createRoute({
  getParentRoute: () => publicRoute,
  path: '/confirm-email',
  validateSearch: emailLinkSearchSchema,
  component: ConfirmEmailPage,
})

// The admin panel: every page below needs a session of an administrator.
const appRoute = createRoute({
  getParentRoute: () => rootRoute,
  id: '_app',
  component: AppLayout,
  beforeLoad: async ({ location }) => {
    await bootstrapSession()

    if (!isAuthenticated()) {
      redirect({ to: '/login', search: { redirect: location.href }, replace: true, throw: true })
    }
  },
})

const dashboardRoute = createRoute({
  getParentRoute: () => appRoute,
  path: '/',
  component: DashboardPage,
  staticData: { titleKey: 'layout.nav.dashboard' },
})

const catalogRoute = createRoute({
  getParentRoute: () => appRoute,
  path: '/catalog',
  component: CatalogPage,
  validateSearch: catalogSearchSchema,
  // Default paging is left out of the URL.
  search: { middlewares: [stripSearchParams(catalogSearchDefaults)] },
  staticData: { titleKey: 'layout.pages.catalog' },
})

// Layout route without a component (renders its child): gives the details page the "Fixtures" breadcrumb.
const fixturesRoute = createRoute({
  getParentRoute: () => appRoute,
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
  createRoute({ getParentRoute: () => appRoute, path, component: ComingSoonPage, staticData: { titleKey } })

// Lists with a details page; each details page gets its list as the breadcrumb. There is no seasons page – seasons
// are managed on the details page of their league.
const sportsRoute = createRoute({
  getParentRoute: () => appRoute,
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
  getParentRoute: () => appRoute,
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
  getParentRoute: () => appRoute,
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
  publicRoute.addChildren([signInRoute, forgotPasswordRoute, resetPasswordRoute, confirmEmailRoute]),
  appRoute.addChildren([
    dashboardRoute,
    fixturesRoute.addChildren([fixturesIndexRoute, fixtureDetailsRoute]),
    sportsRoute.addChildren([sportsIndexRoute, sportDetailsRoute]),
    leaguesRoute.addChildren([leaguesIndexRoute, leagueDetailsRoute]),
    venuesRoute.addChildren([venuesIndexRoute, venueDetailsRoute]),
    catalogRoute,
    settingsRoute,
  ]),
])

export const router = createRouter({ routeTree, defaultPendingComponent: SessionPendingState })

// A session that starts or ends while the app is open (sign-in, expiry, a sign-out in another tab) re-runs the
// guards, which open the requested page or the sign-in page.
const unsubscribeFromSession = useAuthStore.subscribe((state, previous) => {
  if (previous.status !== 'initializing' && state.status !== previous.status) {
    void router.invalidate()
  }
})

// A hot update replaces the router – the old one must stop following the session.
import.meta.hot?.dispose(unsubscribeFromSession)
