// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { create } from 'zustand'

import { type SessionUser } from '../session/accessToken'

// 'initializing' until the stored session has been restored (or found missing).
export type AuthStatus = 'initializing' | 'authenticated' | 'anonymous'

// Why the last session ended without the user signing out, shown on the sign-in page.
export type SessionEndReason = 'expired' | 'forbidden' | 'unavailable'

interface AuthState {
  status: AuthStatus
  // In memory only – never persisted.
  accessToken: string | null
  // Epoch milliseconds.
  expiresAt: number | null
  user: SessionUser | null
  endReason: SessionEndReason | null
}

// Read-only for the UI: only session/authSession.ts changes it.
export const useAuthStore = create<AuthState>()(() => ({
  status: 'initializing',
  accessToken: null,
  expiresAt: null,
  user: null,
  endReason: null,
}))
