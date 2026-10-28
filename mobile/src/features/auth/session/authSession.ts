import { router } from 'expo-router'
import { AppState, type AppStateStatus } from 'react-native'

import { toApiError } from '@/shared/api/apiError'
import { IdentityErrorCode } from '@/shared/api/generated/errors/identity/models'
import { queryClient } from '@/shared/api/queryClient'
import { notify } from '@/shared/feedback/feedbackStore'

import { requestPasswordToken, requestRefreshToken, revokeRefreshToken, type TokenResponse } from '../api/oauthClient'
import { authHrefs } from '../model/authRoutes'
import { type SessionEndReason, useAuthStore } from '../stores/authStore'
import { readAccessToken } from './accessToken'
import { forgetPreviousInstallation } from './installMarker'
import { readRefreshToken, removeRefreshToken, writeRefreshToken } from './refreshTokenStorage'

// The session of the app: the tokens of the password and refresh token grants of the Identity token server.
// The access token lives in memory only (authStore), the refresh token in refreshTokenStorage. Nothing else writes
// the store.
//
// Every refresh rotates the refresh token, and the token server revokes the whole session when an already used one
// comes back after its 30-second leeway – so there is never more than one refresh at a time (refreshInFlight).

// The access token is refreshed this long before it expires, so a request never goes out with an expiring one.
const REFRESH_AHEAD_MS = 60_000
const MIN_REFRESH_DELAY_MS = 5_000
// After a refresh failed for a transient reason (network, 5xx) and the answer gave no Retry-After.
const REFRESH_RETRY_DELAY_MS = 30_000

// The data of the signed-in user (the /api/v1/me endpoints), dropped when the session ends. The public data (fixtures,
// venues, ...) stays cached, so the screens behind do not load again.
const USER_QUERY_PREFIX = '/api/v1/me'

// The session ended for good: no refresh token, a rejected one, or a sign-out while a request was in flight.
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
let refreshTimer: ReturnType<typeof setTimeout> | undefined
let refreshInFlight: Promise<void> | null = null
let bootstrapInFlight: Promise<void> | null = null

const clearRefreshTimer = () => {
  clearTimeout(refreshTimer)
  refreshTimer = undefined
}

// After a transient failure: Retry-After of a 429, or a fixed delay.
const retryDelayOf = (error: unknown): number => {
  const { retryAt } = toApiError(error)
  return retryAt === undefined ? REFRESH_RETRY_DELAY_MS : Math.max(retryAt - Date.now(), MIN_REFRESH_DELAY_MS)
}

const scheduleRefresh = (delay: number) => {
  clearRefreshTimer()
  refreshTimer = setTimeout(() => {
    refreshSession().catch((error: unknown) => {
      if (!(error instanceof SessionEndedError)) {
        scheduleRefresh(retryDelayOf(error))
      }
    })
  }, delay)
}

const isUserQuery = (queryKey: readonly unknown[]) =>
  typeof queryKey[0] === 'string' && queryKey[0].startsWith(USER_QUERY_PREFIX)

// Ends the session on this device: forgets the tokens and the cached data of the user. A session that expired says so
// in the snackbar, with a shortcut back to the sign-in.
export const endSession = (reason: SessionEndReason | null) => {
  sessionGeneration++
  clearRefreshTimer()
  void removeRefreshToken()
  useAuthStore.setState({ status: 'anonymous', accessToken: null, expiresAt: null, user: null, endReason: reason })
  queryClient.removeQueries({ predicate: ({ queryKey }) => isUserQuery(queryKey) })

  if (reason === 'expired') {
    notify.info('auth.session.expired', { label: 'auth.signIn.submit', onPress: () => router.push(authHrefs.signIn) })
  }
}

// Tokens requested before the session ended (a sign-out while a request was in flight) must not sign the user back in.
const isStale = (generation: number) => generation !== sessionGeneration

// The token server has just issued this refresh token to a session that has ended – nobody will ever use it.
const discard = (tokens: TokenResponse) => {
  if (tokens.refresh_token) {
    revokeRefreshToken(tokens.refresh_token).catch(() => undefined)
  }
}

// `generation` is the sessionGeneration read before the request.
const applyTokens = async (tokens: TokenResponse, generation: number) => {
  if (isStale(generation)) {
    discard(tokens)
    throw new SessionEndedError(null)
  }

  // Without a refresh token (no offline_access) the session could not survive the 10 minutes of the access token.
  if (!tokens.refresh_token) {
    endSession(null)
    throw new SessionEndedError(null)
  }

  // Stored before the access token is used: if the app dies now, the next start refreshes with the new token (the old
  // one still works for the 30-second leeway, so a write that never happened costs nothing either).
  await writeRefreshToken(tokens.refresh_token)

  if (isStale(generation)) {
    await removeRefreshToken()
    discard(tokens)
    throw new SessionEndedError(null)
  }

  const expiresAt = Date.now() + tokens.expires_in * 1000
  useAuthStore.setState({
    status: 'authenticated',
    accessToken: tokens.access_token,
    expiresAt,
    user: readAccessToken(tokens.access_token),
    endReason: null,
  })
  scheduleRefresh(Math.max(expiresAt - Date.now() - REFRESH_AHEAD_MS, MIN_REFRESH_DELAY_MS))
}

// Gets a new access token. One refresh at a time: concurrent callers share it. Rejects with SessionEndedError when the
// session is over, with the request error (ApiError) when it failed for a transient reason (the refresh token is then
// kept).
export const refreshSession = (): Promise<void> => {
  refreshInFlight ??= (async () => {
    const refreshToken = await readRefreshToken()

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
        if (!isStale(generation)) {
          endSession('expired')
        }

        throw new SessionEndedError('expired')
      }

      throw error
    }

    await applyTokens(tokens, generation)
  })().finally(() => {
    refreshInFlight = null
  })

  return refreshInFlight
}

// The access token for a request, refreshed first when there is none yet (just after start) or it has expired (e.g.
// after the app was in the background). Null without a session; a failed refresh leaves no or the current token,
// which a protected endpoint then answers with 401.
export const getAccessToken = async (): Promise<string | null> => {
  const { status, accessToken, expiresAt } = useAuthStore.getState()

  if (status === 'authenticated' && (accessToken === null || (expiresAt !== null && expiresAt <= Date.now()))) {
    await refreshSession().catch(() => undefined)
  }

  return useAuthStore.getState().accessToken
}

// Timers do not run while the app is in the background, so the scheduled refresh may come too late.
const onAppStateChange = (state: AppStateStatus) => {
  const { status, expiresAt } = useAuthStore.getState()

  if (
    state === 'active' &&
    status === 'authenticated' &&
    (expiresAt === null || expiresAt - Date.now() < REFRESH_AHEAD_MS)
  ) {
    scheduleRefresh(0)
  }
}

// Restores the stored session once per start of the app. The app counts as signed in as soon as a refresh token is
// found, without waiting for the network: the first refresh runs right after, and the requests wait for it.
export const bootstrapSession = (): Promise<void> => {
  bootstrapInFlight ??= (async () => {
    AppState.addEventListener('change', onAppStateChange)

    await forgetPreviousInstallation()

    if (!(await readRefreshToken())) {
      useAuthStore.setState({ status: 'anonymous' })
      return
    }

    useAuthStore.setState({ status: 'authenticated' })
    scheduleRefresh(0)
  })()

  return bootstrapInFlight
}

// Rejects with the request error (ApiError), e.g. SignIn.InvalidCredentials, SignIn.LockedOut or a 429.
export const signIn = async (email: string, password: string): Promise<void> => {
  const generation = sessionGeneration
  await applyTokens(await requestPasswordToken(email, password), generation)
}

// Signs this device out. The revocation is best effort: the session ends here even when it fails.
export const signOut = async (): Promise<void> => {
  const refreshToken = await readRefreshToken()

  endSession(null)

  if (refreshToken) {
    revokeRefreshToken(refreshToken).catch(() => undefined)
  }
}
