// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { queryClient } from '@/app/queryClient'
import { toApiError } from '@/shared/api/apiError'
import { IdentityErrorCode } from '@/shared/api/generated/errors/identity/models'

import {
  requestPasswordToken,
  requestRefreshToken,
  revokeRefreshToken,
  type TokenResponse,
} from '../api/oauthClient'
import { type SessionEndReason, useAuthStore } from '../stores/authStore'
import { ADMIN_ROLE, readAccessToken } from './accessToken'
import { readRefreshToken, REFRESH_TOKEN_KEY, removeRefreshToken, writeRefreshToken } from './refreshTokenStorage'

// The session of the panel: the tokens of the password and refresh token grants of the Identity token server.
// The access token lives in memory only (authStore), the refresh token in refreshTokenStorage. Nothing else writes
// the store.

// Serializes the refreshes of all tabs: every refresh rotates the refresh token, and the token server revokes the whole
// session when an already used one comes back after its 30-second leeway.
const REFRESH_LOCK = 'sporeo.auth.refresh'

// The access token is refreshed this long before it expires, so a request never goes out with an expiring one.
const REFRESH_AHEAD_MS = 60_000
const MIN_REFRESH_DELAY_MS = 5_000
// After a refresh failed for a transient reason (network, 5xx, 429).
const REFRESH_RETRY_DELAY_MS = 30_000

// The session ended for good: no refresh token, a rejected one or an account that may not use the panel.
export class SessionEndedError extends Error {
  readonly reason: SessionEndReason | null

  constructor(reason: SessionEndReason | null) {
    super('The session has ended.')
    this.name = 'SessionEndedError'
    this.reason = reason
  }
}

// Incremented by every endSession; see isStale.
let sessionGeneration = 0
// The access token whose 403 has already made the session re-read the roles; see recheckRoles.
let rolesCheckedFor: string | null = null
let refreshTimer: ReturnType<typeof setTimeout> | undefined
let refreshInFlight: Promise<void> | null = null
let bootstrapInFlight: Promise<void> | null = null
let listenersAttached = false

const clearRefreshTimer = () => {
  clearTimeout(refreshTimer)
  refreshTimer = undefined
}

const scheduleRefresh = (delay: number) => {
  clearRefreshTimer()
  refreshTimer = setTimeout(() => {
    refreshSession().catch((error: unknown) => {
      if (!(error instanceof SessionEndedError)) {
        scheduleRefresh(REFRESH_RETRY_DELAY_MS)
      }
    })
  }, delay)
}

// Ends the session in this tab: forgets the tokens and the cached admin data. The router guard then sends the user to
// the sign-in page (see router.tsx).
export const endSession = (reason: SessionEndReason | null) => {
  sessionGeneration++
  clearRefreshTimer()
  removeRefreshToken()
  useAuthStore.setState({ status: 'anonymous', accessToken: null, expiresAt: null, user: null, endReason: reason })
  queryClient.clear()
}

// Tokens requested before the session ended (a sign-out while a refresh was in flight, here or in another tab) must
// not sign the user back in. They are stale when this tab has ended its session since the request (generation), or
// when the stored refresh token is no longer the one the refresh sent (another tab signed out or in meanwhile).
const isStale = (generation: number, sentRefreshToken: string | undefined) =>
  generation !== sessionGeneration || (sentRefreshToken !== undefined && readRefreshToken() !== sentRefreshToken)

// `generation` is the sessionGeneration read before the request; `sentRefreshToken` the token a refresh sent.
const applyTokens = (tokens: TokenResponse, generation: number, sentRefreshToken?: string) => {
  if (isStale(generation, sentRefreshToken)) {
    // The token server has just issued this refresh token – revoke it, nobody will ever use it.
    if (tokens.refresh_token) {
      revokeRefreshToken(tokens.refresh_token).catch(() => undefined)
    }

    // Signed out in another tab whose storage event has not reached this one yet.
    if (!readRefreshToken() && useAuthStore.getState().status === 'authenticated') {
      endSession(null)
    }

    throw new SessionEndedError(null)
  }

  const user = readAccessToken(tokens.access_token)

  if (!user?.roles.includes(ADMIN_ROLE) || !tokens.refresh_token) {
    // Other accounts get tokens too – the panel signs them out at once, so their refresh token cannot be used here.
    if (tokens.refresh_token) {
      revokeRefreshToken(tokens.refresh_token).catch(() => undefined)
    }

    endSession('forbidden')
    throw new SessionEndedError('forbidden')
  }

  writeRefreshToken(tokens.refresh_token)

  const expiresAt = Date.now() + tokens.expires_in * 1000
  useAuthStore.setState({ status: 'authenticated', accessToken: tokens.access_token, expiresAt, user, endReason: null })
  scheduleRefresh(Math.max(expiresAt - Date.now() - REFRESH_AHEAD_MS, MIN_REFRESH_DELAY_MS))
}

// Without the Web Locks API (old browsers) the refreshes are serialized within this tab only.
const withRefreshLock = (refresh: () => Promise<void>): Promise<void> =>
  'locks' in navigator ? navigator.locks.request(REFRESH_LOCK, refresh) : refresh()

// Gets a new access token. One refresh at a time: concurrent callers share it. Rejects with SessionEndedError when the
// session is over, with the request error when it failed for a transient reason (the refresh token is then kept).
export const refreshSession = (): Promise<void> => {
  refreshInFlight ??= withRefreshLock(async () => {
    // Read inside the lock: another tab may have rotated the token while this one waited.
    const refreshToken = readRefreshToken()

    if (!refreshToken) {
      endSession(null)
      throw new SessionEndedError(null)
    }

    const generation = sessionGeneration
    let tokens: TokenResponse

    try {
      tokens = await requestRefreshToken(refreshToken)
    } catch (error) {
      if (toApiError(error).code === IdentityErrorCode.SignInSessionExpired) {
        // After a sign-out meanwhile the session has already ended – without the "expired" message.
        if (generation === sessionGeneration) {
          endSession('expired')
        }

        throw new SessionEndedError('expired')
      }

      throw error
    }

    applyTokens(tokens, generation, refreshToken)
  }).finally(() => {
    refreshInFlight = null
  })

  return refreshInFlight
}

// The access token for a request, refreshed first when it has already expired (e.g. after the tab slept). Null without
// a session; a failed refresh leaves the current token, which the API then answers with 401.
export const getAccessToken = async (): Promise<string | null> => {
  const { status, expiresAt } = useAuthStore.getState()

  if (status === 'authenticated' && expiresAt !== null && expiresAt <= Date.now()) {
    await refreshSession().catch(() => undefined)
  }

  return useAuthStore.getState().accessToken
}

// A 403 may mean the account has lost the Admin role since this access token was issued. A refresh reads the roles
// again and signs such an account out – once per access token, not on every refused request.
export const recheckRoles = () => {
  const { status, accessToken } = useAuthStore.getState()

  if (status !== 'authenticated' || !accessToken || accessToken === rolesCheckedFor) {
    return
  }

  rolesCheckedFor = accessToken
  refreshSession().catch(() => undefined)
}

const onStorage = (event: StorageEvent) => {
  // A null key means the whole storage was cleared.
  if (event.key !== REFRESH_TOKEN_KEY && event.key !== null) {
    return
  }

  const { status } = useAuthStore.getState()
  const refreshToken = readRefreshToken()

  if (!refreshToken && status === 'authenticated') {
    // Signed out in another tab, which has already revoked the token.
    endSession(null)
  } else if (refreshToken && status === 'anonymous') {
    // Signed in in another tab.
    bootstrapInFlight = null
    void bootstrapSession()
  }
}

// Timers of hidden tabs are throttled, so the scheduled refresh may come late.
const onVisibilityChange = () => {
  const { status, expiresAt } = useAuthStore.getState()

  if (document.visibilityState === 'visible' && status === 'authenticated' && expiresAt !== null) {
    if (expiresAt - Date.now() < REFRESH_AHEAD_MS) {
      scheduleRefresh(0)
    }
  }
}

const attachListeners = () => {
  if (!listenersAttached) {
    listenersAttached = true
    window.addEventListener('storage', onStorage)
    document.addEventListener('visibilitychange', onVisibilityChange)
  }
}

// Restores the stored session once per page load; every protected route awaits it.
export const bootstrapSession = (): Promise<void> => {
  attachListeners()

  bootstrapInFlight ??= (async () => {
    if (useAuthStore.getState().status === 'authenticated') {
      return
    }

    if (!readRefreshToken()) {
      useAuthStore.setState({ status: 'anonymous' })
      return
    }

    try {
      await refreshSession()
    } catch (error) {
      if (!(error instanceof SessionEndedError)) {
        // The refresh token stays: a reload restores the session once the API is reachable again.
        useAuthStore.setState({ status: 'anonymous', endReason: 'unavailable' })
      }
    }
  })()

  return bootstrapInFlight
}

// Rejects with the request error (ApiError) or with SessionEndedError('forbidden') for an account that may
// not use the panel.
export const signIn = async (email: string, password: string): Promise<void> => {
  const generation = sessionGeneration
  applyTokens(await requestPasswordToken(email, password), generation)
}

// Signs this browser out. The revocation is best effort: the session ends here even when it fails.
export const signOut = () => {
  const refreshToken = readRefreshToken()

  endSession(null)

  if (refreshToken) {
    revokeRefreshToken(refreshToken).catch(() => undefined)
  }
}
