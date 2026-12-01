// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import * as SecureStore from 'expo-secure-store'

// The refresh token outlives a restart of the app; the access token stays in memory only. Keychain (iOS) and
// Keystore-backed storage (Android) – never AsyncStorage for tokens. The expo-secure-store plugin keeps it out of
// Android Auto Backup, and THIS_DEVICE_ONLY keeps it out of iCloud backups and device transfers.
const REFRESH_TOKEN_KEY = 'sporeo.auth.refreshToken'

// Readable only while the device is unlocked: the app refreshes its session only in the foreground.
// TODO: Switch to AFTER_FIRST_UNLOCK_THIS_DEVICE_ONLY once push notifications or background work need the session
// while the device is locked.
const OPTIONS: SecureStore.SecureStoreOptions = {
  keychainAccessible: SecureStore.WHEN_UNLOCKED_THIS_DEVICE_ONLY,
}

// The store could not be read (e.g. the device is locked during a start in the background). The stored token may
// well be valid, so nothing is deleted: the caller tries again later.
export class RefreshTokenUnreadableError extends Error {
  constructor() {
    super('The refresh token cannot be read now.')
    this.name = 'RefreshTokenUnreadableError'
  }
}

// The current token: undefined until read. One process holds the session, so nothing changes it behind this module's
// back. It is ahead of the store while `unsaved` is set.
let cached: string | null | undefined
// A token already in use whose write failed (e.g. the device locked mid-refresh). The one in the store has been rotated
// and is dead, so this one must not be lost: it is written again on the next storage call (see saveUnsaved).
let unsaved: string | null = null

// The native calls are serialized, so a sign-out followed at once by a sign-in never ends with the old token deleted
// after the new one was written.
let queue: Promise<unknown> = Promise.resolve()

const enqueue = <T>(operation: () => Promise<T>): Promise<T> => {
  const next = queue.then(operation, operation)
  queue = next.catch(() => undefined)
  return next
}

const saveUnsaved = async () => {
  if (unsaved === null) {
    return
  }

  try {
    await SecureStore.setItemAsync(REFRESH_TOKEN_KEY, unsaved, OPTIONS)
    unsaved = null
  } catch {
    // Kept in memory; the next storage call tries again.
  }
}

// Rejects with RefreshTokenUnreadableError when the store cannot be read now.
export const readRefreshToken = (): Promise<string | null> =>
  enqueue(async () => {
    await saveUnsaved()

    if (cached === undefined) {
      try {
        cached = await SecureStore.getItemAsync(REFRESH_TOKEN_KEY, OPTIONS)
      } catch {
        throw new RefreshTokenUnreadableError()
      }
    }

    return cached
  })

// Never rejects: the token is in use from now on, also when the store refuses it for now (see `unsaved`).
export const writeRefreshToken = (refreshToken: string): Promise<void> =>
  enqueue(async () => {
    cached = refreshToken
    unsaved = refreshToken
    await saveUnsaved()
  })

// For the moments the store becomes writable again, e.g. the app coming back to the foreground.
export const saveUnsavedRefreshToken = (): Promise<void> => enqueue(saveUnsaved)

export const removeRefreshToken = (): Promise<void> =>
  enqueue(async () => {
    cached = null
    unsaved = null
    await SecureStore.deleteItemAsync(REFRESH_TOKEN_KEY, OPTIONS).catch(() => undefined)
  })
