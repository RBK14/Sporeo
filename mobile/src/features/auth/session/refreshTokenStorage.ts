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

// The stored token, once read: undefined until then. One process holds the session, so nothing changes it behind
// this module's back.
let cached: string | null | undefined

// The native writes are serialized, so a sign-out followed at once by a sign-in never ends with the old token
// deleted after the new one was written.
let queue: Promise<unknown> = Promise.resolve()

const enqueue = <T>(operation: () => Promise<T>): Promise<T> => {
  const next = queue.then(operation, operation)
  queue = next.catch(() => undefined)
  return next
}

export const readRefreshToken = (): Promise<string | null> =>
  enqueue(async () => {
    if (cached === undefined) {
      try {
        cached = await SecureStore.getItemAsync(REFRESH_TOKEN_KEY, OPTIONS)
      } catch {
        // An unreadable entry (e.g. a Keystore key lost after the screen lock changed) cannot be used anyway.
        cached = null
        await SecureStore.deleteItemAsync(REFRESH_TOKEN_KEY, OPTIONS).catch(() => undefined)
      }
    }

    return cached
  })

// Rejects when the token cannot be stored: the session would not survive a restart, so it is not started.
export const writeRefreshToken = (refreshToken: string): Promise<void> =>
  enqueue(async () => {
    await SecureStore.setItemAsync(REFRESH_TOKEN_KEY, refreshToken, OPTIONS)
    cached = refreshToken
  })

export const removeRefreshToken = (): Promise<void> =>
  enqueue(async () => {
    cached = null
    await SecureStore.deleteItemAsync(REFRESH_TOKEN_KEY, OPTIONS).catch(() => undefined)
  })
