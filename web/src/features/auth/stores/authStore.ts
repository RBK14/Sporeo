import { create } from 'zustand'

interface AuthState {
  accessToken: string | null
  setAccessToken: (accessToken: string) => void
  clearAccessToken: () => void
}

// TODO: Replace the mocked token with the real sign-in flow once Identity is available.
export const useAuthStore = create<AuthState>()((set) => ({
  accessToken: 'mock-access-token',
  setAccessToken: (accessToken) => set({ accessToken }),
  clearAccessToken: () => set({ accessToken: null }),
}))
