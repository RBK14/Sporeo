import axios, { type AxiosError, type AxiosInstance, type AxiosRequestConfig, type CreateAxiosDefaults } from 'axios'

import { useAuthStore } from '@/features/auth/stores/authStore'

const REQUEST_TIMEOUT_MS = 15_000

const createApi = (baseURL: string | undefined, defaults?: CreateAxiosDefaults): AxiosInstance =>
  axios.create({
    baseURL,
    timeout: REQUEST_TIMEOUT_MS,
    headers: { 'Content-Type': 'application/json' },
    // Arrays as repeated keys (Statuses=a&Statuses=b) – ASP.NET Core does not bind the default `Statuses[]=a`.
    paramsSerializer: { indexes: null },
    ...defaults,
  })

export const Api = createApi(process.env.EXPO_PUBLIC_FIXTURES_API_URL)

// Location API is a separate service with public endpoints only – no auth interceptors.
export const LocationApi = createApi(process.env.EXPO_PUBLIC_LOCATION_API_URL)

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

// Caller options extend the generated headers and params instead of replacing them.
const send = <T>(instance: AxiosInstance, config: AxiosRequestConfig, options?: AxiosRequestConfig): Promise<T> =>
  instance<T>({
    ...config,
    ...options,
    headers: { ...config.headers, ...options?.headers },
    // Axios types params as `any`; Orval always passes plain objects.
    params: { ...(config.params as object | undefined), ...(options?.params as object | undefined) },
  }).then(({ data }) => data)

// Orval mutators – every generated request goes through Api / LocationApi instead of the default axios instance.
// Declared with explicit parameters: Orval reads the signature to generate the `options` argument.
export const apiInstance = <T>(config: AxiosRequestConfig, options?: AxiosRequestConfig): Promise<T> =>
  send<T>(Api, config, options)

export const locationApiInstance = <T>(config: AxiosRequestConfig, options?: AxiosRequestConfig): Promise<T> =>
  send<T>(LocationApi, config, options)

export type ErrorType<Error> = AxiosError<Error>

export type BodyType<BodyData> = BodyData
