// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

// The refresh token outlives a reload and is shared by the tabs; the access token stays in memory only.
// Also the key the tabs watch (storage event) to follow a sign-in or sign-out made in another tab.
export const REFRESH_TOKEN_KEY = 'sporeo.auth.refreshToken'

// Used only when the storage is blocked (e.g. by the privacy settings): the session then lasts until a reload.
let memoryRefreshToken: string | null = null

// Read from the storage every time, not cached: another tab may have rotated the token meanwhile.
export const readRefreshToken = (): string | null => {
  try {
    return localStorage.getItem(REFRESH_TOKEN_KEY)
  } catch {
    return memoryRefreshToken
  }
}

export const writeRefreshToken = (refreshToken: string) => {
  try {
    localStorage.setItem(REFRESH_TOKEN_KEY, refreshToken)
  } catch {
    memoryRefreshToken = refreshToken
  }
}

export const removeRefreshToken = () => {
  memoryRefreshToken = null

  try {
    localStorage.removeItem(REFRESH_TOKEN_KEY)
  } catch {
    // Nothing was stored.
  }
}
