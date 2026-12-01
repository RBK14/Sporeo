// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type NearbyFixtureListItemResponse } from '../api/generated/models'

// A nearby fixture with the API's decimal strings turned into numbers.
export interface NearbyFixture {
  id: string
  name: string
  startDate: string
  sportName: string
  leagueName: string | null
  distanceKm: number
  latitude: number
  longitude: number
  venueName: string
  venueCity: string | null
}

export const toNearbyFixture = (item: NearbyFixtureListItemResponse): NearbyFixture => ({
  id: item.id,
  name: item.name,
  startDate: item.startDate,
  sportName: item.sportName,
  leagueName: item.leagueName,
  distanceKm: Number(item.distanceInMeters) / 1000,
  latitude: Number(item.latitude),
  longitude: Number(item.longitude),
  venueName: item.venueName,
  venueCity: item.venueCity,
})
