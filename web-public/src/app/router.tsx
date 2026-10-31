import { createRootRoute, createRouter } from '@tanstack/react-router'

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router
  }
}

// The pages (landing, download) are added as children of the root route in the next stages.
const rootRoute = createRootRoute()

const routeTree = rootRoute.addChildren([])

export const router = createRouter({ routeTree })
