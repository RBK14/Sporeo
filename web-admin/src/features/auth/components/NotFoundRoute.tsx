// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { Navigate, useLocation } from '@tanstack/react-router'

import { NotFoundPage } from '@/shared/components/NotFoundPage'
import { AppLayout } from '@/shared/layout/AppLayout'

import { useAuthStore } from '../stores/authStore'

// An unknown URL: the not-found page inside the panel for an administrator, the sign-in page for anyone else – so no
// screen of the panel shows without a session. The root route has restored the session before this renders.
export const NotFoundRoute = () => {
  const isAuthenticated = useAuthStore((state) => state.status === 'authenticated')
  const href = useLocation({ select: (location) => location.href })

  if (!isAuthenticated) {
    return <Navigate to="/login" search={{ redirect: href }} replace />
  }

  return (
    <AppLayout>
      <NotFoundPage />
    </AppLayout>
  )
}
