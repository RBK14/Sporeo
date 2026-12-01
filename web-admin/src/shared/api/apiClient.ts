// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import axios, { type AxiosError, type AxiosRequestConfig } from 'axios'

import {
  endSession,
  getAccessToken,
  recheckRoles,
  refreshSession,
  SessionEndedError,
} from '@/features/auth/session/authSession'
import { useAuthStore } from '@/features/auth/stores/authStore'
import { GatewayErrorCode, type GatewayProblem } from '@/shared/api/generated/errors/gateway/models'

import { type ApiError, toApiError } from './apiError'

declare module 'axios' {
  interface AxiosRequestConfig {
    // How a request was retried after a 401: with a token another request had already refreshed, or after its own
    // refresh. A 401 after 'refreshed' ends the session, so a request is retried at most twice.
    authRetry?: 'newerToken' | 'refreshed'
  }
}

// The gateway: every API of the backend, the token endpoint included (see features/auth/api/oauthClient.ts).
export const Api = axios.create({
  baseURL: import.meta.env.VITE_API_URL,
  headers: { 'Content-Type': 'application/json' },
  // Arrays as repeated keys (Statuses=a&Statuses=b) – ASP.NET Core does not bind the default `Statuses[]=a`.
  paramsSerializer: { indexes: null },
})

const bearer = (accessToken: string) => `Bearer ${accessToken}`

Api.interceptors.request.use(async (config) => {
  const accessToken = await getAccessToken()

  if (accessToken) {
    config.headers.Authorization = bearer(accessToken)
  }

  return config
})

Api.interceptors.response.use(undefined, async (error: AxiosError<Partial<GatewayProblem>>) => {
  const { config, response } = error

  if (!config || useAuthStore.getState().status !== 'authenticated') {
    return Promise.reject(error)
  }

  if (response?.status === 401) {
    if (config.authRetry === 'refreshed') {
      // Rejected right after a refresh – the session is no longer valid.
      endSession('expired')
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
      // A session that has ended is shown by the sign-in page, so the 401 stays. A refresh that failed for a transient
      // reason (network, 5xx, 429) keeps the session: the request failed for that reason, not for the token.
      return Promise.reject(refreshError instanceof SessionEndedError ? error : toApiError(refreshError))
    }

    // The request interceptor sets the new token.
    return Api({ ...config, authRetry: 'refreshed' })
  }

  if (response?.status === 403 && response.data?.code === GatewayErrorCode.AuthForbidden) {
    recheckRoles()
  }

  return Promise.reject(error)
})

// Orval mutator – every generated request goes through Api instead of the default axios instance.
// Caller options extend the generated headers and params instead of replacing them. A failure is rejected as ApiError,
// after the interceptor above has handled the session.
export const apiInstance = <T>(
  config: AxiosRequestConfig,
  options?: AxiosRequestConfig,
): Promise<T> =>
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

// The error type of the generated hooks. The problem types Orval passes describe the body, which ApiError has already
// read, so they are not used.
export type ErrorType<_Problem> = ApiError

export type BodyType<BodyData> = BodyData
