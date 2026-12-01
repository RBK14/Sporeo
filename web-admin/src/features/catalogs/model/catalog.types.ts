// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

// View types of the catalog page. Sports and leagues are used as returned by the API; only the paging counts
// are normalized in mapCatalog.
import { type CatalogLeagueResponse, type CatalogSportResponse } from '../api/generated/models'

export type CatalogSport = CatalogSportResponse
export type CatalogLeague = CatalogLeagueResponse

export interface CatalogPageData {
  // Sports of the requested page, each with all of its leagues.
  sports: CatalogSport[]
  // Number of sports across all pages.
  totalCount: number
}
