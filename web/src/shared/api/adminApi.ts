import axios, { type AxiosError, type AxiosRequestConfig } from 'axios'

import { useAuthStore } from '@/features/auth/stores/authStore'

export const AdminApi = axios.create({
  baseURL: import.meta.env.VITE_FIXTURES_API_URL,
  headers: { 'Content-Type': 'application/json' },
  // Arrays as repeated keys (Statuses=a&Statuses=b) – ASP.NET Core does not bind the default `Statuses[]=a`.
  paramsSerializer: { indexes: null },
})

AdminApi.interceptors.request.use((config) => {
  const { accessToken } = useAuthStore.getState()

  if (accessToken) {
    config.headers.Authorization = `Bearer ${accessToken}`
  }

  return config
})

// Orval mutator – every generated request goes through AdminApi instead of the default axios instance.
// Caller options extend the generated headers and params instead of replacing them.
export const adminApiInstance = <T>(
  config: AxiosRequestConfig,
  options?: AxiosRequestConfig,
): Promise<T> =>
  AdminApi<T>({
    ...config,
    ...options,
    headers: { ...config.headers, ...options?.headers },
    // Axios types params as `any`; Orval always passes plain objects.
    params: { ...(config.params as object | undefined), ...(options?.params as object | undefined) },
  }).then(({ data }) => data)

export type ErrorType<Error> = AxiosError<Error>

export type BodyType<BodyData> = BodyData
