import axios, { type AxiosError, type AxiosRequestConfig } from 'axios'

import { useAuthStore } from '@/features/auth/stores/authStore'

import { type ApiError, toApiError } from './apiError'

const REQUEST_TIMEOUT_MS = 15_000

// The gateway: every API sits behind it under its own path prefix, so one instance serves them all.
export const Api = axios.create({
  baseURL: process.env.EXPO_PUBLIC_API_URL,
  timeout: REQUEST_TIMEOUT_MS,
  headers: { 'Content-Type': 'application/json' },
  // Arrays as repeated keys (Statuses=a&Statuses=b) – ASP.NET Core does not bind the default `Statuses[]=a`.
  paramsSerializer: { indexes: null },
})

Api.interceptors.request.use((config) => {
  const { accessToken } = useAuthStore.getState()

  if (accessToken) {
    config.headers.Authorization = `Bearer ${accessToken}`
  }

  return config
})

Api.interceptors.response.use(undefined, async (error: AxiosError) => {
  // An expired or revoked token – drop it so the UI falls back to the signed-out state.
  // TODO: Try a refresh-token round trip first once Identity issues refresh tokens.
  if (error.response?.status === 401 && useAuthStore.getState().accessToken) {
    await useAuthStore.getState().clearAccessToken()
  }

  return Promise.reject(error)
})

// Orval mutator – every generated request goes through Api instead of the default axios instance. Caller options
// extend the generated headers and params instead of replacing them. A failure is always rejected as ApiError.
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
