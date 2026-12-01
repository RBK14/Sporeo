// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

// Fixture lifecycle statuses, synchronization states and venue geocoding statuses as documented by the Fixtures
// API (OpenAPI).
// The generated DTOs type them as plain strings, so values outside these lists must still be handled.
export const FIXTURE_STATUSES = ['Scheduled', 'Live', 'Postponed', 'Cancelled', 'Finished', 'Unknown'] as const

export type FixtureStatus = (typeof FIXTURE_STATUSES)[number]

export const isFixtureStatus = (value: string): value is FixtureStatus =>
  (FIXTURE_STATUSES as readonly string[]).includes(value)

export const SYNC_STATES = ['Synced', 'ManuallyLocked', 'LocalOnly'] as const

export type SyncState = (typeof SYNC_STATES)[number]

export const isSyncState = (value: string): value is SyncState =>
  (SYNC_STATES as readonly string[]).includes(value)

export const GEOCODING_STATUSES = ['Pending', 'Resolved', 'NotFound', 'Failed'] as const

export type GeocodingStatus = (typeof GEOCODING_STATUSES)[number]

export const isGeocodingStatus = (value: string): value is GeocodingStatus =>
  (GEOCODING_STATUSES as readonly string[]).includes(value)
