// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useEffect } from 'react'
import { AppState } from 'react-native'

import i18n, { detectDeviceLanguage } from '@/shared/i18n'

// iOS restarts the app when the system language changes; Android may only resume it.
// Re-detect on every return to the foreground so both platforms follow the device setting.
export const useDeviceLanguageSync = () => {
  useEffect(() => {
    const subscription = AppState.addEventListener('change', (status) => {
      const language = detectDeviceLanguage()

      if (status === 'active' && language !== i18n.language) {
        void i18n.changeLanguage(language)
      }
    })

    return () => subscription.remove()
  }, [])
}
