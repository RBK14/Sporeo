import * as SecureStore from 'expo-secure-store'
import { create } from 'zustand'

// Keychain (iOS) / Keystore-backed storage (Android) – never AsyncStorage for tokens.
const ACCESS_TOKEN_KEY = 'sporeo.accessToken'

interface AuthState {
  accessToken: string | null
  // False until the persisted token has been read – gate auth-dependent UI on it.
  isHydrated: boolean
  hydrate: () => Promise<void>
  setAccessToken: (accessToken: string) => Promise<void>
  clearAccessToken: () => Promise<void>
}

// TODO: Wire the real sign-in flow once Identity is available.
export const useAuthStore = create<AuthState>()((set) => ({
  accessToken: null,
  isHydrated: false,
  hydrate: async () => {
    const accessToken = await SecureStore.getItemAsync(ACCESS_TOKEN_KEY)
    set({ accessToken, isHydrated: true })
  },
  setAccessToken: async (accessToken) => {
    await SecureStore.setItemAsync(ACCESS_TOKEN_KEY, accessToken)
    set({ accessToken })
  },
  clearAccessToken: async () => {
    await SecureStore.deleteItemAsync(ACCESS_TOKEN_KEY)
    set({ accessToken: null })
  },
}))
