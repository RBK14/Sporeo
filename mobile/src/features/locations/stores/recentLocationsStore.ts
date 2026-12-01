// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import AsyncStorage from '@react-native-async-storage/async-storage'
import { z } from 'zod'
import { create } from 'zustand'
import { createJSONStorage, persist, type StateStorage } from 'zustand/middleware'

const STORAGE_KEY = 'sporeo.recentLocations.v2'
// v1 held the names and addresses of Google places, which the EEA terms forbid storing.
const LEGACY_STORAGE_KEY = 'sporeo.recentLocations.v1'
// The dropdown shows only the newest few; the rest move up when one is removed.
const MAX_ENTRIES = 20
const DAY_MS = 24 * 60 * 60 * 1000
// Entries not picked for a year are dropped – the terms allow keeping a place id, but Google recommends
// refreshing ids older than that.
const UNUSED_ENTRY_MAX_AGE_MS = 365 * DAY_MS

const recentLocationSchema = z.object({
  placeId: z.string().min(1),
  // The text the user typed when picking the place – user content. Google names (mainText,
  // secondaryText) must not be stored under the EEA terms.
  label: z.string(),
  lat: z.number().min(-90).max(90),
  lng: z.number().min(-180).max(180),
  // ISO – when the coordinates were fetched from the backend (the EEA terms allow caching them for 30 days).
  fetchedAt: z.string().datetime(),
  // ISO – when the user last picked the location.
  lastUsedAt: z.string().datetime(),
})

export type RecentLocation = z.infer<typeof recentLocationSchema>

// Entries are checked one by one, so a single broken entry does not wipe the whole history.
const persistedStateSchema = z.object({ entries: z.array(z.unknown()) })

interface RecentLocationsState {
  // Newest first; the first entry is the last picked location.
  entries: RecentLocation[]
  // False until the history has been read – show a loading state, not an empty list.
  hasHydrated: boolean
  // Puts the entry first; `replacedPlaceId` drops an older entry whose place id Google has changed
  // (the place id itself may be stored indefinitely).
  upsert: (entry: RecentLocation, replacedPlaceId?: string) => void
  // Marks a picked entry as used without refetching it.
  touch: (placeId: string) => void
  remove: (placeId: string) => void
}

// Not sensitive data, so AsyncStorage rather than SecureStore. The app works without the history,
// so storage failures are swallowed.
const safeAsyncStorage: StateStorage = {
  getItem: async (name) => {
    try {
      return await AsyncStorage.getItem(name)
    } catch {
      return null
    }
  },
  setItem: async (name, value) => {
    try {
      await AsyncStorage.setItem(name, value)
    } catch {
      // The history is a convenience – keep it in memory for this run.
    }
  },
  removeItem: async (name) => {
    try {
      await AsyncStorage.removeItem(name)
    } catch {
      // As above.
    }
  },
}

// Best-effort removal of the old history with Google names; a failure only leaves unused data behind.
void AsyncStorage.removeItem(LEGACY_STORAGE_KEY).catch(() => undefined)

// Corrupted or outdated data starts an empty history; invalid and long unused entries are dropped silently.
const parsePersistedEntries = (persisted: unknown): RecentLocation[] => {
  const result = persistedStateSchema.safeParse(persisted)

  if (!result.success) {
    return []
  }

  const now = Date.now()
  return result.data.entries
    .flatMap((candidate) => {
      const entry = recentLocationSchema.safeParse(candidate)
      return entry.success ? [entry.data] : []
    })
    .filter((entry) => now - Date.parse(entry.lastUsedAt) < UNUSED_ENTRY_MAX_AGE_MS)
    .slice(0, MAX_ENTRIES)
}

export const useRecentLocationsStore = create<RecentLocationsState>()(
  persist(
    (set) => ({
      entries: [],
      hasHydrated: false,
      upsert: (entry, replacedPlaceId) =>
        set(({ entries }) => ({
          entries: [
            entry,
            ...entries.filter(({ placeId }) => placeId !== entry.placeId && placeId !== replacedPlaceId),
          ].slice(0, MAX_ENTRIES),
        })),
      touch: (placeId) =>
        set(({ entries }) => {
          const entry = entries.find((candidate) => candidate.placeId === placeId)

          if (!entry) {
            return {}
          }

          return {
            entries: [
              { ...entry, lastUsedAt: new Date().toISOString() },
              ...entries.filter((candidate) => candidate !== entry),
            ],
          }
        }),
      remove: (placeId) => set(({ entries }) => ({ entries: entries.filter((entry) => entry.placeId !== placeId) })),
    }),
    {
      name: STORAGE_KEY,
      storage: createJSONStorage(() => safeAsyncStorage),
      partialize: ({ entries }) => ({ entries }),
      merge: (persisted, current) => ({ ...current, entries: parsePersistedEntries(persisted) }),
      // Called after a failed read as well – the history then simply starts empty.
      onRehydrateStorage: () => () => useRecentLocationsStore.setState({ hasHydrated: true }),
    },
  ),
)

// The EEA terms allow keeping the coordinates for 30 days; an older entry is refetched by its place id.
export const COORDINATES_MAX_AGE_MS = 30 * DAY_MS

export const hasFreshCoordinates = (entry: RecentLocation): boolean =>
  Date.now() - Date.parse(entry.fetchedAt) < COORDINATES_MAX_AGE_MS
