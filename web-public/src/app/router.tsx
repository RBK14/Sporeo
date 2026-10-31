import { createRootRoute, createRoute, createRouter } from '@tanstack/react-router'

import { DownloadPage } from '@/features/download/pages/DownloadPage'
import { LandingPage } from '@/features/landing/pages/LandingPage'
import { NotFoundPage } from '@/shared/components/NotFoundPage'
import { PublicLayout } from '@/shared/layout/PublicLayout'

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router
  }
}

const rootRoute = createRootRoute({ component: PublicLayout, notFoundComponent: NotFoundPage })

const landingRoute = createRoute({ getParentRoute: () => rootRoute, path: '/', component: LandingPage })

// /download/android is not a route: Caddy serves the APK there (see features/download/model/downloadLinks.ts).
const downloadRoute = createRoute({ getParentRoute: () => rootRoute, path: '/download', component: DownloadPage })

const routeTree = rootRoute.addChildren([landingRoute, downloadRoute])

export const router = createRouter({ routeTree, scrollRestoration: true })
