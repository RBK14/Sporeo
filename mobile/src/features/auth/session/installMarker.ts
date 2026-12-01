// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import AsyncStorage from '@react-native-async-storage/async-storage'

import { removeRefreshToken } from './refreshTokenStorage'

// Set on the first start of an installation. AsyncStorage is deleted with the app, the iOS Keychain is not.
const INSTALL_MARKER_KEY = 'sporeo.installed'

// A reinstalled app starts signed out: on iOS the refresh token of the previous installation is still in the Keychain,
// so the first start of an installation drops it. Android deletes both with the app, so the drop finds nothing there.
export const forgetPreviousInstallation = async (): Promise<void> => {
  try {
    if ((await AsyncStorage.getItem(INSTALL_MARKER_KEY)) !== null) {
      return
    }
  } catch {
    // Without a readable marker the token is kept: signing the user out on every start would be worse.
    return
  }

  await removeRefreshToken()
  await AsyncStorage.setItem(INSTALL_MARKER_KEY, '1').catch(() => undefined)
}
