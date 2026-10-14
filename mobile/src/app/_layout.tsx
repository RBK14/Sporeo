import { Stack } from 'expo-router'
import * as SplashScreen from 'expo-splash-screen'
import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'

import { useAuthStore } from '@/features/auth/stores/authStore'
import { AppProviders } from '@/shared/providers/AppProviders'

// Keep the native splash until the persisted session is read – avoids a signed-out flash.
void SplashScreen.preventAutoHideAsync()

// Rendered inside AppProviders – that is where i18n is initialised.
function RootStack() {
  const { t } = useTranslation()

  return (
    <Stack>
      <Stack.Screen name="(events)" options={{ title: t('common.screens.fixtures'), headerShown: false }} />
    </Stack>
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
    </AppProviders>
  )
}
