import axios, { type AxiosError, type AxiosRequestConfig } from 'axios'

import { useAuthStore } from '@/features/auth/stores/authStore'

export const AdminApi = axios.create({
  baseURL: import.meta.env.VITE_FIXTURES_API_URL,
  headers: { 'Content-Type': 'application/json' },
})

AdminApi.interceptors.request.use((config) => {
  const { accessToken } = useAuthStore.getState()

  if (accessToken) {
    config.headers.Authorization = `Bearer ${accessToken}`
  }

  return config
})

// Orval mutator – every generated request goes through AdminApi instead of the default axios instance.
export const adminApiInstance = <T>(
  config: AxiosRequestConfig,
  options?: AxiosRequestConfig,
): Promise<T> => AdminApi<T>({ ...config, ...options }).then(({ data }) => data)

export type ErrorType<Error> = AxiosError<Error>

export type BodyType<BodyData> = BodyData
