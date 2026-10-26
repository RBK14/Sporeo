import { QueryClient } from '@tanstack/react-query'
import { isAxiosError } from 'axios'

const MAX_RETRIES = 3

// A missing or refused token will not change on retry – the API client already refreshed it once.
const isAuthError = (error: unknown): boolean =>
  isAxiosError(error) && (error.response?.status === 401 || error.response?.status === 403)

// Outside React as well: signing out clears the cached admin data.
export const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      retry: (failureCount, error) => !isAuthError(error) && failureCount < MAX_RETRIES,
    },
  },
})
