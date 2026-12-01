// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type GetAdminFixturesParams } from '../api/generated/models'
import { type FixturesSearch } from './fixturesSearch'

// Day filters cover whole days in the user's time zone.
const startOfDay = (day: string) => new Date(`${day}T00:00:00`).toISOString()
const endOfDay = (day: string) => new Date(`${day}T23:59:59.999`).toISOString()

// Filters left undefined are not sent (axios skips undefined params).
export const toFixturesParams = (search: FixturesSearch): GetAdminFixturesParams => ({
  PageNumber: search.page,
  PageSize: search.pageSize,
  SearchTerm: search.search,
  Statuses: search.statuses,
  DateFrom: search.from && startOfDay(search.from),
  DateTo: search.to && endOfDay(search.to),
  SportId: search.sportId,
  LeagueId: search.leagueId,
  SeasonId: search.seasonId,
  VenueId: search.venueId,
  ProviderKey: search.provider,
  SyncStates: search.syncStates,
  IncludeDeleted: search.deleted,
})
