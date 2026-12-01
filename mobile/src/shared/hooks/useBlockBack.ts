// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useEffect } from 'react'
import { BackHandler } from 'react-native'

// The Android back button does nothing while isBlocked. The screen also turns off the iOS swipe back
// (gestureEnabled) and its own back arrow; removing it from the navigator (e.g. by a Stack.Protected guard) still works.
export const useBlockBack = (isBlocked: boolean) => {
  useEffect(() => {
    if (!isBlocked) {
      return
    }

    const subscription = BackHandler.addEventListener('hardwareBackPress', () => true)
    return () => subscription.remove()
  }, [isBlocked])
}
