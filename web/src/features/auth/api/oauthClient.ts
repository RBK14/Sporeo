import axios, { isAxiosError } from 'axios'

import { IdentityErrorCode, type IdentityOAuthError } from '@/shared/api/generated/errors/identity/models'

import { getRetryAfterSeconds } from './identityProblem'

// The OAuth client of the panel. Only this client gets the Admin role in its tokens.
const CLIENT_ID = 'sporeo-web'

// Without it no refresh token is issued.
const OFFLINE_ACCESS_SCOPE = 'offline_access'

const REQUEST_TIMEOUT_MS = 15_000

// The token endpoints are described by discovery, not by OpenAPI, so Orval generates no client for them. No
// interceptors: a failed refresh must not trigger another refresh.
const OAuthHttp = axios.create({
  baseURL: import.meta.env.VITE_API_URL,
  timeout: REQUEST_TIMEOUT_MS,
})

export interface TokenResponse {
  access_token: string
  // Seconds; counted from the response, so the clock of the browser does not matter.
  expires_in: number
  refresh_token?: string
  token_type: string
}

// URLSearchParams is sent as application/x-www-form-urlencoded, the format RFC 6749 requires.
const postForm = <T>(path: string, params: Record<string, string>) =>
  OAuthHttp.post<T>(path, new URLSearchParams({ ...params, client_id: CLIENT_ID })).then(({ data }) => data)

export const requestPasswordToken = (email: string, password: string) =>
  postForm<TokenResponse>('connect/token', {
    grant_type: 'password',
    username: email,
    password,
    scope: OFFLINE_ACCESS_SCOPE,
  })

// Every refresh rotates the refresh token: the response carries the one to use next time.
export const requestRefreshToken = (refreshToken: string) =>
  postForm<TokenResponse>('connect/token', { grant_type: 'refresh_token', refresh_token: refreshToken })

// Signs this browser out; the access token already issued stays valid until it expires.
export const revokeRefreshToken = (refreshToken: string) =>
  postForm<unknown>('connect/revoke', { token: refreshToken, token_type_hint: 'refresh_token' }).then(() => undefined)

export type OAuthFailure =
  | { kind: 'invalidCredentials' }
  | { kind: 'lockedOut' }
  | { kind: 'emailNotConfirmed' }
  | { kind: 'sessionExpired' }
  | { kind: 'rateLimited'; retryAfterSeconds: number }
  | { kind: 'network' }
  | { kind: 'unknown' }

const failureByCode: Partial<Record<IdentityErrorCode, OAuthFailure>> = {
  [IdentityErrorCode.SignInInvalidCredentials]: { kind: 'invalidCredentials' },
  [IdentityErrorCode.SignInLockedOut]: { kind: 'lockedOut' },
  [IdentityErrorCode.SignInEmailNotConfirmed]: { kind: 'emailNotConfirmed' },
  [IdentityErrorCode.SignInSessionExpired]: { kind: 'sessionExpired' },
}

// The Sporeo code tells apart the causes that share an OAuth code. Errors OpenIddict writes on its own (e.g. a revoked
// or expired refresh token) have no code, only `invalid_grant`.
export const parseOAuthError = (error: unknown): OAuthFailure => {
  if (!isAxiosError<Partial<IdentityOAuthError>>(error)) {
    return { kind: 'unknown' }
  }

  if (!error.response) {
    return { kind: 'network' }
  }

  if (error.response.status === 429) {
    return { kind: 'rateLimited', retryAfterSeconds: getRetryAfterSeconds(error) }
  }

  const { error: oauthError, error_code: code } = error.response.data ?? {}
  const failure = code && failureByCode[code]

  if (failure) {
    return failure
  }

  return oauthError === 'invalid_grant' ? { kind: 'sessionExpired' } : { kind: 'unknown' }
}
