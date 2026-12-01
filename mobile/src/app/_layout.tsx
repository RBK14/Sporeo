// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { Stack } from 'expo-router'
import * as SplashScreen from 'expo-splash-screen'
import { useEffect } from 'react'

import { bootstrapSession } from '@/features/auth/session/authSession'
import { useAuthStore } from '@/features/auth/stores/authStore'
import { FeedbackSnackbar } from '@/shared/components/FeedbackSnackbar'
import { AppProviders } from '@/shared/providers/AppProviders'

// Keep the native splash until the stored session is read – avoids a signed-out flash. It does not wait for the
// network: the first refresh runs behind the app.
void SplashScreen.preventAutoHideAsync()

function RootStack() {
  const isSignedIn = useAuthStore((state) => state.status === 'authenticated')

  return (
    // Every screen renders the shared ScreenHeader itself.
    <Stack screenOptions={{ headerShown: false }}>
      {/* Once signed in, the group is removed, so the modal closes on its own over the screen that opened it. */}
      <Stack.Protected guard={!isSignedIn}>
        <Stack.Screen name="(auth)" options={{ presentation: 'modal' }} />
      </Stack.Protected>
      <Stack.Protected guard={isSignedIn}>
        <Stack.Screen name="notifications" />
        {/* Removed once the account is deleted, so the screen closes on its own over the guest profile. */}
        <Stack.Screen name="account/delete" />
      </Stack.Protected>
    </Stack>
  )
}

export default function RootLayout() {
  const isSessionKnown = useAuthStore((state) => state.status !== 'unknown')

  useEffect(() => {
    void bootstrapSession()
  }, [])

  useEffect(() => {
    if (isSessionKnown) {
      SplashScreen.hide()
    }
  }, [isSessionKnown])

  if (!isSessionKnown) {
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
