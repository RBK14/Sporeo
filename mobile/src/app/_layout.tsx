import { Stack } from 'expo-router'
import * as SplashScreen from 'expo-splash-screen'
import { useEffect } from 'react'

import { useAuthStore } from '@/features/auth/stores/authStore'
import { FeedbackSnackbar } from '@/shared/components/FeedbackSnackbar'
import { AppProviders } from '@/shared/providers/AppProviders'

// Keep the native splash until the persisted session is read – avoids a signed-out flash.
void SplashScreen.preventAutoHideAsync()

function RootStack() {
  return (
    // Every screen renders the shared ScreenHeader itself.
    <Stack screenOptions={{ headerShown: false }} />
  )
}

export default function RootLayout() {
  const isHydrated = useAuthStore((state) => state.isHydrated)

  useEffect(() => {
    void useAuthStore.getState().hydrate()
  }, [])

  useEffect(() => {
    if (isHydrated) {
      SplashScreen.hide()
    }
  }, [isHydrated])

  if (!isHydrated) {
    return null
  }

  return (
    <AppProviders>
      <RootStack />
      {/* Over every screen, so a message outlives the screen that sent it. */}
      <FeedbackSnackbar />
    </AppProviders>
  )
}
