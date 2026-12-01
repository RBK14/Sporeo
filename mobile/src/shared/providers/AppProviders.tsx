// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import '@/shared/i18n'

import { QueryClientProvider } from '@tanstack/react-query'
import { ThemeProvider } from 'expo-router'
import { StatusBar } from 'expo-status-bar'
import { type PropsWithChildren, useEffect } from 'react'
import { useColorScheme } from 'react-native'
import { PaperProvider } from 'react-native-paper'

import { queryClient, subscribeToAppFocus } from '@/shared/api/queryClient'
import { useDeviceLanguageSync } from '@/shared/hooks/useDeviceLanguageSync'
import { darkTheme, lightTheme, navigationDarkTheme, navigationLightTheme } from '@/shared/theme'

export function AppProviders({ children }: PropsWithChildren) {
  const isDark = useColorScheme() === 'dark'

  useDeviceLanguageSync()
  useEffect(subscribeToAppFocus, [])

  return (
    <QueryClientProvider client={queryClient}>
      <PaperProvider theme={isDark ? darkTheme : lightTheme}>
        <ThemeProvider value={isDark ? navigationDarkTheme : navigationLightTheme}>
          <StatusBar style={isDark ? 'light' : 'dark'} />
          {children}
        </ThemeProvider>
      </PaperProvider>
    </QueryClientProvider>
  )
}
