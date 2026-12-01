// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import axios from 'axios'

import { toApiError } from '@/shared/api/apiError'

// The OAuth client of the app, registered in the Identity token server. Its tokens never carry the Admin role.
const CLIENT_ID = 'sporeo-mobile'

// Without it no refresh token is issued.
const OFFLINE_ACCESS_SCOPE = 'offline_access'

const REQUEST_TIMEOUT_MS = 15_000

// The token endpoints are described by discovery, not by OpenAPI, so Orval generates no client for them. They are
// reached through the gateway like every API. No interceptors: a failed refresh must not trigger another refresh.
const OAuthHttp = axios.create({
  baseURL: process.env.EXPO_PUBLIC_API_URL,
  timeout: REQUEST_TIMEOUT_MS,
})

export interface TokenResponse {
  access_token: string
  // Seconds; counted from the response, so the clock of the device does not matter.
  expires_in: number
  refresh_token?: string
  token_type: string
}

// URLSearchParams is sent as application/x-www-form-urlencoded, the format RFC 6749 requires. A failure is rejected as
// ApiError: its code tells apart the causes that share an OAuth error (see toApiError). The ApiError keeps no request
// body, so the password or the refresh token never reaches a log through it.
const postForm = <T>(path: string, params: Record<string, string>) =>
  OAuthHttp.post<T>(path, new URLSearchParams({ ...params, client_id: CLIENT_ID }).toString(), {
    headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
  }).then(
    ({ data }) => data,
    (error: unknown) => Promise.reject(toApiError(error)),
  )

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

// Signs this device out; the access token already issued stays valid until it expires.
export const revokeRefreshToken = (refreshToken: string) =>
  postForm<unknown>('connect/revoke', { token: refreshToken, token_type_hint: 'refresh_token' }).then(() => undefined)
