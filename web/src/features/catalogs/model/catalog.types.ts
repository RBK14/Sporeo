// View-ready catalog data derived from PagedResponseOfCatalogSportResponse (counts normalized to numbers).
import { type CatalogLeagueResponse, type CatalogSportResponse } from '../api/generated/models'

// The API shapes are already view-ready – nothing to normalize.
export type CatalogSport = CatalogSportResponse
export type CatalogLeague = CatalogLeagueResponse

export interface CatalogPageData {
  // Sports of the requested page, each with all of its leagues.
  sports: CatalogSport[]
  // Number of sports across all pages.
  totalCount: number
}
