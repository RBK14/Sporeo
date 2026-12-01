// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { create } from 'zustand'

import { type SessionUser } from '../session/accessToken'

// 'unknown' until the stored refresh token has been read at start; 'authenticated' as soon as there is one, before
// the first refresh confirms it, so a start without a connection does not sign the user out.
export type AuthStatus = 'unknown' | 'authenticated' | 'anonymous'

// Why the last session ended without the user signing out.
export type SessionEndReason = 'expired'

interface AuthState {
  status: AuthStatus
  // In memory only – never persisted. Null also while authenticated, until the first refresh after start succeeds.
  accessToken: string | null
  // Epoch milliseconds.
  expiresAt: number | null
  // From the access token; null until one is issued.
  user: SessionUser | null
  endReason: SessionEndReason | null
}

// Read-only for the UI: only session/authSession.ts changes it.
export const useAuthStore = create<AuthState>()(() => ({
  status: 'unknown',
  accessToken: null,
  expiresAt: null,
  user: null,
  endReason: null,
}))
