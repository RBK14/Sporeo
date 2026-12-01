// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

// Options of the record pickers (sport, league, …) shared by the filters and forms of the admin pages.

// The largest page the API returns. Sports and leagues of one sport are expected to fit in it.
export const LOOKUP_PAGE_SIZE = 100

// Picker options rarely change while a page is open.
export const LOOKUP_STALE_TIME_MS = 5 * 60_000

export interface LookupOption {
  id: string
  name: string
}

export const toLookupOptions = ({ items }: { items: LookupOption[] }): LookupOption[] =>
  items.map(({ id, name }) => ({ id, name }))
