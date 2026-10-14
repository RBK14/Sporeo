import { focusManager, onlineManager, QueryClient } from '@tanstack/react-query'
import * as Network from 'expo-network'
import { AppState, type AppStateStatus, Platform } from 'react-native'

const STALE_TIME_MS = 60_000

export const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: STALE_TIME_MS,
      retry: 2,
    },
  },
})

// React Native has no window focus/online events – bridge them from AppState and expo-network.
onlineManager.setEventListener((setOnline) => {
  const subscription = Network.addNetworkStateListener((state) => setOnline(state.isConnected !== false))
  return () => subscription.remove()
})

const onAppStateChange = (status: AppStateStatus) => {
  if (Platform.OS !== 'web') {
    focusManager.setFocused(status === 'active')
  }
}

export const subscribeToAppFocus = () => {
  const subscription = AppState.addEventListener('change', onAppStateChange)
  return () => subscription.remove()
}
