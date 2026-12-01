// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import axios, { type AxiosError, type AxiosRequestConfig } from 'axios'

import { getAccessToken, refreshSession, SessionEndedError } from '@/features/auth/session/authSession'
import { useAuthStore } from '@/features/auth/stores/authStore'

import { type ApiError, toApiError } from './apiError'

declare module 'axios' {
  interface AxiosRequestConfig {
    // How a request was retried after a 401: with a token another request had already refreshed, or after its own
    // refresh. A 401 after 'refreshed' is final, so a request is retried at most twice.
    authRetry?: 'newerToken' | 'refreshed'
  }
}

const REQUEST_TIMEOUT_MS = 15_000

// The gateway: every API sits behind it under its own path prefix, so one instance serves them all. The token endpoint
// has its own client (features/auth/api/oauthClient.ts).
export const Api = axios.create({
  baseURL: process.env.EXPO_PUBLIC_API_URL,
  timeout: REQUEST_TIMEOUT_MS,
  headers: { 'Content-Type': 'application/json' },
  // Arrays as repeated keys (Statuses=a&Statuses=b) – ASP.NET Core does not bind the default `Statuses[]=a`.
  paramsSerializer: { indexes: null },
})

const bearer = (accessToken: string) => `Bearer ${accessToken}`

// Every request carries the access token of the session; the public routes of the gateway accept it and ignore it.
Api.interceptors.request.use(async (config) => {
  const accessToken = await getAccessToken()

  if (accessToken) {
    config.headers.Authorization = bearer(accessToken)
  }

  return config
})

// A 401 of a signed-in user: the access token has expired or been revoked. One refresh and one retry. Only a refused
// refresh token ends the session (see refreshSession): a 401 right after a successful refresh is the endpoint's own
// answer (e.g. a clock skew or stale signing keys behind it), so it fails this request and keeps the session.
Api.interceptors.response.use(undefined, async (error: AxiosError) => {
  const { config, response } = error

  if (!config || response?.status !== 401 || useAuthStore.getState().status !== 'authenticated') {
    return Promise.reject(error)
  }

  if (config.authRetry === 'refreshed') {
    return Promise.reject(error)
  }

  const { accessToken } = useAuthStore.getState()

  // A concurrent request has refreshed the token since this one was sent: retry with it, without another refresh.
  if (!config.authRetry && accessToken && config.headers.Authorization !== bearer(accessToken)) {
    return Api({ ...config, authRetry: 'newerToken' })
  }

  try {
    await refreshSession()
  } catch (refreshError) {
    // A session that has ended is told by the snackbar (see endSession), so the 401 stays. A refresh that failed for a
    // transient reason (network, 5xx, 429) keeps the session: the request failed for that reason, not for the token.
    return Promise.reject(refreshError instanceof SessionEndedError ? error : toApiError(refreshError))
  }

  // The request interceptor sets the new token.
  return Api({ ...config, authRetry: 'refreshed' })
})

// Orval mutator – every generated request goes through Api instead of the default axios instance. Caller options
// extend the generated headers and params instead of replacing them. A failure is rejected as ApiError, after the
// interceptor above has handled the session.
// Declared with explicit parameters: Orval reads the signature to generate the `options` argument.
export const apiInstance = <T>(config: AxiosRequestConfig, options?: AxiosRequestConfig): Promise<T> =>
  Api<T>({
    ...config,
    ...options,
    headers: { ...config.headers, ...options?.headers },
    // Axios types params as `any`; Orval always passes plain objects.
    params: { ...(config.params as object | undefined), ...(options?.params as object | undefined) },
  }).then(
    ({ data }) => data,
    (error: unknown) => Promise.reject(toApiError(error)),
  )

// The error type of the generated hooks: whatever the endpoint documents, the mutator rejects with ApiError.
export type ErrorType<_Error> = ApiError

export type BodyType<BodyData> = BodyData
