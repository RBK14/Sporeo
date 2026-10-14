import { useGetExternalProviders } from '../api/generated/providersApi'

// Providers records can be synchronized from. The list changes only with a deployment, so it is loaded once.
export const useExternalProviders = () => useGetExternalProviders({ query: { staleTime: Infinity } })
